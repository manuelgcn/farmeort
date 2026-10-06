using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class BattleService(
    ITournamentRepository tournaments,
    IPlayerSkillRepository playerSkills,
    IUserRepository users,
    IEloCalculator elo) : IBattleService
{
    public Battle CastSkill(int battleId, int playerId, int skillId)
    {
        var (tournament, battle) = FindBattle(battleId);
        battle.Cast(playerId, skillId, playerSkills.GetAllByPlayerId(playerId).Select(playerSkill => playerSkill.Skill),
            tournament.RequiredSkillIds);
        tournaments.Update(tournament);

        return battle;
    }

    public Battle Resolve(int battleId, int organizerId, int winnerId, string? comment)
    {
        var (tournament, battle) = FindBattle(battleId);
        tournament.EnsureOrganizedBy(organizerId);

        battle.Resolve(winnerId, comment, elo.Calculate);
        foreach (var participant in battle.Participants)
        {
            users.Update(participant.Registration.Player);
        }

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
        if (viewer.Role == Role.Organizer)
        {
            tournament.EnsureOrganizedBy(viewer.Id);
        }

        return DetailsOf(tournament)
            .Where(detail => filter.Status == null || detail.Battle.Status == filter.Status)
            .Where(detail => filter.Round == null || detail.Round == filter.Round)
            .Where(detail => filter.PlayerId == null || Plays(detail.Battle, filter.PlayerId.Value))
            .Where(detail => viewer.Role != Role.Player || Plays(detail.Battle, viewer.Id))
            .ToList();
    }

    public BattleDetail GetDetail(int battleId, User viewer)
    {
        var tournament = tournaments.GetByBattleId(battleId)
                         ?? throw new BattleNotFoundException($"No existe una batalla con id {battleId}.");
        if (viewer.Role == Role.Organizer)
        {
            tournament.EnsureOrganizedBy(viewer.Id);
        }

        var detail = DetailsOf(tournament).Single(detail => detail.Battle.Id == battleId);
        if (viewer.Role == Role.Player && !Plays(detail.Battle, viewer.Id))
        {
            throw new NotBattleParticipantException($"El jugador {viewer.Id} no participa de la batalla {battleId}.");
        }

        return detail;
    }

    private static IEnumerable<BattleDetail> DetailsOf(Tournament tournament) => tournament.GetRounds()
        .SelectMany(round => round.Battles.Select(battle => new BattleDetail(tournament.Id, round.Number, battle)));

    private static bool Plays(Battle battle, int playerId) =>
        battle.Participants.Any(participant => participant.Registration.Player.Id == playerId);

    private (Tournament Tournament, Battle Battle) FindBattle(int battleId)
    {
        var tournament = tournaments.GetByBattleId(battleId)
                         ?? throw new BattleNotFoundException($"No existe una batalla con id {battleId}.");

        return (tournament,
            tournament.GetRounds().SelectMany(round => round.Battles).Single(battle => battle.Id == battleId));
    }
}