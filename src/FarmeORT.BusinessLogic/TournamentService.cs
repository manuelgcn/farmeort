using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class TournamentService(
    ITournamentRepository tournaments,
    IUserRepository users,
    ISkillRepository skills,
    IPlayerSkillRepository repertoire,
    IEloRuleRepository eloRules,
    ITransactionRunner transactions,
    IAuditLogger auditLogger) : ITournamentService
{
    public Tournament Create(Tournament tournament, User actor) =>
        transactions.Execute(() =>
        {
            tournament.EnsureStartDateIsNotPast();
            EnsureCodeIsAvailable(tournament.Code);
            EnsureHasOrganizerRole(GetOrganizer(tournament.OrganizerId));
            tournament.EloRule = GetEloRule(tournament.EloRuleId);

            var saved = tournaments.Add(tournament);
            auditLogger.Record(AuditEntityType.Tournament, saved.Id, $"Se creó el torneo '{saved.Code}'.", actor);
            return saved;
        });

    // Las skills obligatorias se asocian aparte (2.4), así que el PUT no las reemplaza.
    // El cupo va primero: es lo único que puede chocar con las inscripciones del torneo guardado,
    // y si falla no tiene que quedar nada modificado a medias.
    private static void ReplaceAttributes(Tournament tournament, Tournament changes)
    {
        tournament.Capacity = changes.Capacity;
        tournament.Code = changes.Code;
        tournament.Name = changes.Name;
        tournament.Description = changes.Description;
        tournament.SetDates(changes.StartDate, changes.EndDate);
        tournament.OrganizerId = changes.OrganizerId;
        tournament.EloRuleId = changes.EloRuleId;
        tournament.EloRule = changes.EloRule;
    }

    private static void EnsureHasOrganizerRole(User organizer)
    {
        if (organizer.Role != Role.Organizer)
        {
            throw new OrganizerRoleRequiredException(
                $"El usuario {organizer.Id} no tiene rol Organizador y no puede organizar torneos.");
        }
    }

    public Tournament Update(int id, Tournament changes, User actor) =>
        transactions.Execute(() =>
        {
            var tournament = GetById(id);
            tournament.EnsureIsOpen();
            EnsureCodeIsAvailable(changes.Code, excludeTournamentId: id);
            var nextOrganizer = GetOrganizer(changes.OrganizerId);
            EnsureHasOrganizerRole(nextOrganizer);
            var rule = GetEloRule(changes.EloRuleId);
            var differences = TournamentAuditDescription.DescribeChanges(tournament, changes, rule);
            if (tournament.OrganizerId != changes.OrganizerId)
            {
                var previousOrganizer = GetOrganizerEvenIfDeleted(tournament.OrganizerId);
                differences.Add($"Organizador: '{previousOrganizer.Nickname} (#{previousOrganizer.Id})' → '{nextOrganizer.Nickname} (#{nextOrganizer.Id})'");
            }

            changes.EloRule = rule;
            ReplaceAttributes(tournament, changes);
            tournaments.Update(tournament);
            if (differences.Count > 0)
            {
                auditLogger.Record(AuditEntityType.Tournament, tournament.Id,
                    $"Se modificó el torneo: {string.Join("; ", differences)}.", actor);
            }

            return tournament;
        });

    public Tournament SetStatus(int id, TournamentStatus status, User actor, string? reason = null)
    {
        if (status == TournamentStatus.Cancelled)
        {
            if (actor.Role != Role.Administrator)
            {
                throw new ForbiddenException("Solo un Administrador puede cancelar un torneo.");
            }

            var cancelledTournament = GetById(id);
            return ChangeStatus(cancelledTournament, cancelledTournament.Cancel, actor);
        }

        // JsonStringEnumConverter acepta números: un valor fuera del enum también se rechaza acá.
        if (status is not (TournamentStatus.Finished or TournamentStatus.Suspended or TournamentStatus.InProgress))
        {
            throw new ValidationException(
                "Solo se puede pasar un torneo a estado Cancelled, Finished, Suspended o InProgress.");
        }

        // D9: finalizar, suspender y reanudar son del Organizador dueño; cancelar, del Administrador.
        if (actor.Role != Role.Organizer)
        {
            throw new ForbiddenException("Solo un Organizador puede finalizar, suspender o reanudar un torneo.");
        }

        var tournament = GetById(id);
        tournament.EnsureOrganizedBy(actor.Id);
        Action transition = status switch
        {
            TournamentStatus.Suspended => () => tournament.Suspend(reason),
            TournamentStatus.InProgress => tournament.Resume,
            _ => tournament.Finish, // después de la validación, solo puede ser Finished
        };
        return ChangeStatus(tournament, transition, actor);
    }

    private Tournament ChangeStatus(Tournament tournament, Action transition, User actor) =>
        transactions.Execute(() =>
        {
            var previous = tournament.Status;
            transition();
            tournaments.Update(tournament);
            // Solo un torneo Suspendido guarda motivo: reanudar y cancelar lo borran.
            auditLogger.Record(AuditEntityType.Tournament, tournament.Id,
                TournamentAuditDescription.StatusChange(previous, tournament.Status, tournament.SuspensionReasonSentence), actor);
            return tournament;
        });

    public Tournament GetById(int id) =>
        tournaments.GetById(id) ?? throw new TournamentNotFoundException($"No existe un torneo con id {id}.");

    public IEnumerable<TournamentSummary> GetAll(TournamentFilter filter, User? viewer)
    {
        EnsureDateRangeIsValid(filter);

        return tournaments.GetAll(MatchesFilter(filter, viewer))
            .Select(tournament => new TournamentSummary(tournament, GetOrganizerEvenIfDeleted(tournament.OrganizerId)))
            .ToList();
    }

    public TournamentDetail GetDetail(int id, User? viewer)
    {
        var tournament = GetById(id);
        EnsureIsVisibleTo(tournament, viewer);

        return new TournamentDetail(
            tournament,
            GetOrganizerEvenIfDeleted(tournament.OrganizerId),
            tournament.RequiredSkillIds.Select(GetSkill).ToList(),
            PlayersInBracket(tournament));
    }

    // Para el anónimo un Cancelado no existe: mismo 404 y mismo mensaje que un id inexistente.
    private static void EnsureIsVisibleTo(Tournament tournament, User? viewer)
    {
        if (viewer is null && tournament.Status == TournamentStatus.Cancelled)
        {
            throw new TournamentNotFoundException($"No existe un torneo con id {tournament.Id}.");
        }
    }

    // Los Eliminados siguen en el cuadro: sin ellos no se puede dibujar quién jugó las rondas ya resueltas.
    // Decisión de bitácora mientras el foro no responde si "jugadores aceptados" los incluye (02/10).
    private static List<Registration> PlayersInBracket(Tournament tournament) =>
        tournament.Registrations.Where(registration => registration.Status != RegistrationStatus.Cancelled).ToList();

    private static void EnsureDateRangeIsValid(TournamentFilter filter)
    {
        if (filter.From > filter.To)
        {
            throw new ValidationException("La fecha 'from' del filtro no puede ser posterior a la fecha 'to'.");
        }
    }

    // Aclaración del foro (10/09): solo el anónimo deja de ver los Cancelados; cualquier rol autenticado los ve.
    private static Expression<Func<Tournament, bool>> MatchesFilter(TournamentFilter filter, User? viewer)
    {
        var isAnonymous = viewer is null;

        return tournament =>
            (!isAnonymous || tournament.Status != TournamentStatus.Cancelled) &&
            (filter.Status == null || tournament.Status == filter.Status) &&
            (filter.Name == null || tournament.Name.ToUpper().Contains(filter.Name.ToUpper())) &&
            (filter.MandatorySkillId == null || tournament.RequiredSkillIds.Contains(filter.MandatorySkillId.Value)) &&
            (filter.From == null || tournament.EndDate >= filter.From) &&
            (filter.To == null || tournament.StartDate <= filter.To);
    }

    private User GetOrganizer(int organizerId) =>
        users.GetById(organizerId) ?? throw new UserNotFoundException($"No existe un usuario con id {organizerId}.");

    private EloRule GetEloRule(int id) =>
        eloRules.GetById(id) ?? throw new EloRuleNotFoundException($"No existe una regla de ELO con id {id}.");

    // Un torneo ya creado sigue mostrando a su organizador aunque este haya sido dado de baja.
    private User GetOrganizerEvenIfDeleted(int organizerId) =>
        users.GetByIdIncludingDeleted(organizerId) ?? throw new UserNotFoundException($"No existe un usuario con id {organizerId}.");

    public IEnumerable<Skill> SetMandatorySkills(int id, List<int> skillIds, User organizer) =>
        transactions.Execute(() =>
        {
            var tournament = GetById(id);
            tournament.EnsureOrganizedBy(organizer.Id);
            tournament.EnsureIsOpen();
            // Una skill ya asociada puede conservarse o quitarse aunque se haya desactivado;
            // solo una asociación nueva exige que esté activa (2.2 y 2.4).
            var previousSkillIds = tournament.RequiredSkillIds.ToHashSet();
            var mandatorySkills = skillIds.Select(GetSkill).ToList();
            var newSkills = mandatorySkills.Where(skill => !previousSkillIds.Contains(skill.Id)).ToList();
            EnsureSkillsAreActive(newSkills);
            EnsurePlayersHaveSkills(tournament.Registrations, skillIds);
            var changed = !previousSkillIds.SetEquals(skillIds);
            var previous = DescribeMandatorySkills(tournament.RequiredSkillIds.Select(GetSkill).ToList());

            tournament.RequiredSkillIds = skillIds;
            tournaments.Update(tournament);
            if (changed)
            {
                var current = DescribeMandatorySkills(mandatorySkills);
                auditLogger.Record(AuditEntityType.Tournament, tournament.Id,
                    $"Se modificaron las skills obligatorias: {previous} → {current}.", organizer);
            }

            return mandatorySkills;
        });

    private static string DescribeMandatorySkills(List<Skill> mandatorySkills) =>
        mandatorySkills.Count == 0 ? "ninguna" : string.Join(", ", mandatorySkills.Select(skill => skill.Code));

    private Skill GetSkill(int id) =>
        skills.GetById(id) ?? throw new SkillNotFoundException($"No existe una skill con id {id}.");

    private static void EnsureSkillsAreActive(List<Skill> mandatorySkills)
    {
        var inactiveSkill = mandatorySkills.FirstOrDefault(skill => !skill.IsActive);
        if (inactiveSkill is not null)
        {
            throw new InactiveSkillException(
                $"La skill {inactiveSkill.Id} está inactiva y no puede ser obligatoria en un torneo.");
        }
    }

    private void EnsurePlayersHaveSkills(IEnumerable<Registration> registrations, List<int> skillIds)
    {
        var nicknames = registrations
            .Where(registration => registration.Status == RegistrationStatus.Accepted)
            .Select(registration => registration.Player)
            .Where(player => skillIds.Any(skillId => repertoire.GetByPlayerAndSkill(player.Id, skillId) is null))
            .Select(player => player.Nickname)
            .ToList();

        if (nicknames.Count > 0)
        {
            throw new PlayersMissingMandatorySkillException(
                $"Jugadores inscriptos que no tienen todas las skills obligatorias en su repertorio: {string.Join(", ", nicknames)}.");
        }
    }

    private void EnsureCodeIsAvailable(string code, int? excludeTournamentId = null)
    {
        if (tournaments.ExistsByCode(code, excludeTournamentId))
        {
            throw new TournamentCodeAlreadyExistsException($"Ya existe un torneo con el código '{code}'.");
        }
    }
}