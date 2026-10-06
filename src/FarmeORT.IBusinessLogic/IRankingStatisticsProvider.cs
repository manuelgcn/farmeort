namespace FarmeORT.IBusinessLogic;

public interface IRankingStatisticsProvider
{
    IReadOnlyDictionary<int, RankingStatistics> GetByPlayerIds(IReadOnlyCollection<int> playerIds);
}