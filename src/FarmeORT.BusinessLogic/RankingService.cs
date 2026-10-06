using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class RankingService(
    IUserRepository users,
    ITournamentRepository tournaments,
    IRankingStatisticsProvider statistics) : IRankingService
{
    public IReadOnlyList<RankingEntry> GetRanking(int top = 10, int? tournamentId = null) =>
        users.GetAll(user => true)
            .OrderByDescending(user => user.Elo)
            .ThenBy(user => user.Id)
            .Take(top)
            .Select((player, index) =>
            {
                var playerStatistics = statistics.GetByPlayerId(player.Id);
                return new RankingEntry(index + 1, player.Nickname, player.Elo,
                    playerStatistics.BattlesWon, playerStatistics.BattlesLost);
            }).ToList();
}
