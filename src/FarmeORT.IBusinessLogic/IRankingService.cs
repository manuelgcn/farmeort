namespace FarmeORT.IBusinessLogic;

public interface IRankingService
{
    IReadOnlyList<RankingEntry> GetRanking(int top = 10, int? tournamentId = null);
}
