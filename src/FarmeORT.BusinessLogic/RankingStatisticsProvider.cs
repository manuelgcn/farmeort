using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class RankingStatisticsProvider(ITournamentRepository tournaments) : IRankingStatisticsProvider
{
    public RankingStatistics GetByPlayerId(int playerId)
    {
        var battles = tournaments.GetAll()
            .SelectMany(tournament => tournament.GetRounds())
            .SelectMany(round => round.Battles)
            .Where(battle => battle.Status == BattleStatus.Finished && battle.Winner is not null &&
                battle.Participants.Any(participant => participant.Registration.Player.Id == playerId))
            .DistinctBy(battle => battle.Id)
            .ToList();

        return new RankingStatistics(
            battles.Count(battle => battle.Winner!.Registration.Player.Id == playerId),
            battles.Count(battle => battle.Winner!.Registration.Player.Id != playerId));
    }
}
