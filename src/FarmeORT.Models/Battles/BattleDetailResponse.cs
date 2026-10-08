using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;

namespace FarmeORT.Models.Battles;

public sealed record BattleDetailResponse(
    int Id,
    int TournamentId,
    int Round,
    BattleStatus Status,
    IReadOnlyList<BattlePlayerResponse> Participants,
    int? CurrentPlayerId,
    IReadOnlyList<BattleTurnResponse> Turns,
    string? VerdictComment,
    DateTime? FinishedAt)
{
    public static BattleDetailResponse FromEntity(BattleDetail detail)
    {
        var summary = BattleSummaryResponse.FromEntity(detail);

        return new BattleDetailResponse(
            summary.Id, summary.TournamentId, summary.Round, summary.Status, summary.Participants, summary.CurrentPlayerId,
            detail.Battle.Turns.Select(BattleTurnResponse.FromEntity).ToList(),
            detail.Battle.VerdictComment, detail.Battle.FinishedAt);
    }
}