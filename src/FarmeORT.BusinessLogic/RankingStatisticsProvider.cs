using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class RankingStatisticsProvider(ITournamentRepository tournaments) : IRankingStatisticsProvider
{
    // Recorre las batallas una sola vez para todo el ranking en lugar de una vez por jugador.
    public IReadOnlyDictionary<int, RankingStatistics> GetByPlayerIds(IReadOnlyCollection<int> playerIds)
    {
        var results = tournaments.GetAll()
            .SelectMany(tournament => tournament.GetRounds())
            .SelectMany(round => round.Battles)
            .Where(battle => battle.Status == BattleStatus.Finished)
            .DistinctBy(battle => battle.Id)
            .SelectMany(battle => battle.Participants.Select(participant =>
                (PlayerId: participant.Registration.Player.Id, Won: participant == battle.Winner)))
            .ToLookup(result => result.PlayerId, result => result.Won);

        return playerIds.Distinct().ToDictionary(id => id,
            id => new RankingStatistics(results[id].Count(won => won), results[id].Count(won => !won)));
    }
}