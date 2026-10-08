using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class RegistrationService(
    ITournamentRepository tournaments,
    IPlayerSkillRepository repertoire,
    TimeProvider clock) : IRegistrationService
{
    public Registration Register(int tournamentId, User player)
    {
        var tournament = GetTournament(tournamentId);
        var declaredSkillIds = repertoire.GetAllByPlayerId(player.Id).Select(declaration => declaration.Skill.Id);

        var registration = tournament.Register(player, declaredSkillIds);
        tournaments.Update(tournament);

        return registration;
    }

    public Registration SetStatus(int tournamentId, int registrationId, RegistrationStatus status, User player)
    {
        // Eliminada la pone el fallo de una batalla (1.9); el jugador solo puede cancelar.
        if (status != RegistrationStatus.Cancelled)
        {
            throw new ValidationException("Una inscripción solo se puede pasar a estado Cancelled.");
        }

        var tournament = GetTournament(tournamentId);

        var registration = tournament.CancelRegistration(registrationId, player);
        tournaments.Update(tournament);

        return registration;
    }

    private Tournament GetTournament(int id) =>
        tournaments.GetById(id) ?? throw new TournamentNotFoundException($"No existe un torneo con id {id}.");

    public IEnumerable<RegistrationEntry> GetAll(RegistrationFilter filter, User viewer)
    {
        EnsureDateRangeIsValid(filter);

        var tournamentFilter = filter.TournamentId is null ? null : GetTournament(filter.TournamentId.Value);

        if (tournamentFilter is not null && viewer.Role == Role.Organizer)
        {
            tournamentFilter.EnsureOrganizedBy(viewer.Id);
        }

        return tournaments.GetAll()
            .SelectMany(tournament => tournament.Registrations.Select(registration => new RegistrationEntry(tournament, registration)))
            .Where(entry => IsInScope(entry, viewer))
            .Where(entry => MatchesFilter(entry, filter))
            .ToList();
    }

    private static void EnsureDateRangeIsValid(RegistrationFilter filter)
    {
        if (filter.From > filter.To)
        {
            throw new ValidationException("La fecha 'from' del filtro no puede ser posterior a la fecha 'to'.");
        }
    }

    private static bool IsInScope(RegistrationEntry entry, User viewer) => viewer.Role switch
    {
        Role.Administrator => true,
        Role.Organizer => entry.Tournament.OrganizerId == viewer.Id,
        _ => entry.Registration.Player.Id == viewer.Id,
    };

    private bool MatchesFilter(RegistrationEntry entry, RegistrationFilter filter) =>
        (filter.TournamentId is null || entry.Tournament.Id == filter.TournamentId) &&
        (filter.Status is null || entry.Registration.Status == filter.Status) &&
        (filter.From is null || LocalDayOf(entry.Registration) >= filter.From) &&
        (filter.To is null || LocalDayOf(entry.Registration) <= filter.To);

    // RegisteredAt se guarda en UTC; el rango de fechas se compara con el día en la zona del servidor,
    // el mismo reloj que usan las demás reglas de "hoy". TimeProvider permite fijar la zona en los tests.
    private DateOnly LocalDayOf(Registration registration) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(registration.RegisteredAt, clock.LocalTimeZone));
}