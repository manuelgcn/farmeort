using FarmeORT.IBusinessLogic;

namespace FarmeORT.Models.Ranking;

public sealed record RankingResponse(int Position, string Nickname, int Elo, int BattlesWon, int BattlesLost)
{
    public static RankingResponse FromEntity(RankingEntry entry) => new(
        entry.Position,
        entry.Nickname,
        entry.Elo,
        entry.BattlesWon,
        entry.BattlesLost);
}
