namespace FarmeORT.IBusinessLogic;

public interface IRankingStatisticsProvider
{
    RankingStatistics GetByPlayerId(int playerId);
}
