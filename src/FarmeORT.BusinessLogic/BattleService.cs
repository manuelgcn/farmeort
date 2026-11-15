using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class BattleService(
    ITournamentRepository tournaments,
    IPlayerSkillRepository playerSkills,
    IEloCalculator elo) : IBattleService
{
    public IEnumerable<PlayerTurnBattle> GetMyTurnBattles(int playerId) => tournaments.GetTurnBattles(playerId)
        .Select(battle => new PlayerTurnBattle(battle.Id, battle.TournamentId, battle.TournamentName,
            battle.Round, battle.OpponentId, battle.OpponentNickname));

    public Battle CastSkill(int battleId, int playerId, int skillId)
    {
        var (tournament, battle) = FindBattle(battleId);
        battle.EnsureCanBeCastBy(playerId);
        tournament.EnsureIsNotSuspended("lanzar una skill");
        battle.Cast(playerId, skillId, playerSkills.GetAllByPlayerId(playerId).Select(playerSkill => playerSkill.Skill),
            tournament.RequiredSkillIds);
        tournaments.Update(tournament);

        return battle;
    }

    public Battle Resolve(int battleId, int organizerId, int winnerId, string? comment)
    {
        var (tournament, battle) = FindBattle(battleId);
        tournament.EnsureOrganizedBy(organizerId);
        tournament.EnsureIsNotSuspended("fallar una batalla");

        battle.Resolve(winnerId, comment, tournament.EloRule.KFactor, elo.Calculate);
        // El agregado incluye ambos jugadores: un único guardado valida el token y persiste todo el fallo.
        tournaments.Update(tournament);

        return battle;
    }

    public IEnumerable<BattleDetail> GetAll(BattleFilter filter, User viewer)
    {
        if (filter.TournamentId is null)
        {
            throw new ValidationException("El filtro tournamentId es obligatorio.");
        }

        var tournament = tournaments.GetById(filter.TournamentId.Value)
            ?? throw new TournamentNotFoundException($"No existe un torneo con id {filter.TournamentId}.");
        EnsureOrganizerOwns(tournament, viewer);
        if (viewer.Role == Role.Player && !ParticipatesIn(tournament, viewer.Id))
        {
            throw new NotBattleParticipantException($"El jugador {viewer.Id} no participa del torneo {tournament.Id}.");
        }

        return DetailsOf(tournament)
            .Where(detail => filter.Status == null || detail.Battle.Status == filter.Status)
            .Where(detail => filter.Round == null || detail.Round == filter.Round)
            .Where(detail => filter.PlayerId == null || Plays(detail.Battle, filter.PlayerId.Value))
            .ToList();
    }

    public BattleDetail GetDetail(int battleId, User viewer)
    {
        var (tournament, detail) = FindDetail(battleId);
        EnsureOrganizerOwns(tournament, viewer);
        if (viewer.Role == Role.Player && !ParticipatesIn(tournament, viewer.Id))
        {
            throw new NotBattleParticipantException($"El jugador {viewer.Id} no participa del torneo de la batalla {battleId}.");
        }

        return detail;
    }

    // Alcance por rol: el Administrador ve todo, el Organizador solo sus torneos y el Jugador los torneos en los que participa.
    private static void EnsureOrganizerOwns(Tournament tournament, User viewer)
    {
        if (viewer.Role == Role.Organizer)
        {
            tournament.EnsureOrganizedBy(viewer.Id);
        }
    }

    private static IEnumerable<BattleDetail> DetailsOf(Tournament tournament) => tournament.GetRounds()
        .SelectMany(round => round.Battles.Select(battle => new BattleDetail(tournament.Id, round.Number, battle)));

    private static bool Plays(Battle battle, int playerId) =>
        battle.Participants.Any(participant => participant.Registration.Player.Id == playerId);

    // Participa quien sigue inscripto (Aceptado o Eliminado) o jugó alguna batalla: cancelar el torneo cancela
    // las inscripciones y sus jugadores siguen viendo lo que jugaron; quien se retiró antes de jugar, no.
    private static bool ParticipatesIn(Tournament tournament, int playerId) =>
        tournament.Registrations.Any(registration =>
            registration.Player.Id == playerId && registration.Status != RegistrationStatus.Cancelled)
        || DetailsOf(tournament).Any(detail => Plays(detail.Battle, playerId));

    private (Tournament Tournament, Battle Battle) FindBattle(int battleId)
    {
        var (tournament, detail) = FindDetail(battleId);

        return (tournament, detail.Battle);
    }

    private (Tournament Tournament, BattleDetail Detail) FindDetail(int battleId)
    {
        var tournament = tournaments.GetByBattleId(battleId)
                         ?? throw new BattleNotFoundException($"No existe una batalla con id {battleId}.");

        return (tournament, DetailsOf(tournament).Single(detail => detail.Battle.Id == battleId));
    }
}