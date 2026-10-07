using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class RegistrationService(
    ITournamentRepository tournaments,
    IPlayerSkillRepository repertoire) : IRegistrationService
{
    public Registration Register(int tournamentId, User player)
    {
        var tournament = GetTournament(tournamentId);
        var declaredSkillIds = repertoire.GetAllByPlayerId(player.Id).Select(declaration => declaration.Skill.Id);

        var registration = tournament.Register(player, declaredSkillIds, DateOnly.FromDateTime(DateTime.Today));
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
        if (filter.From > filter.To)
        {
            throw new ValidationException("La fecha 'from' del filtro no puede ser posterior a la fecha 'to'.");
        }
        
        return tournaments.GetAll()
            .SelectMany(t => t.Registrations.Select(r => new RegistrationEntry(t, r)))
            .Where(entry => viewer.Role == Role.Administrator || 
                            (viewer.Role == Role.Organizer && entry.Tournament.OrganizerId == viewer.Id) ||
                            entry.Registration.Player.Id == viewer.Id)
            .Where(entry => filter.Status is null || entry.Registration.Status == filter.Status)
            .ToList();
    }
    
}