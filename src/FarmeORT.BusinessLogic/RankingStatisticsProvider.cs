using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class RankingStatisticsProvider(ITournamentRepository tournaments) : IRankingStatisticsProvider
{
    public RankingStatistics GetByPlayerId(int playerId) => new(0, 0);
}
