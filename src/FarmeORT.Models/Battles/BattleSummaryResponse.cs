using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;

namespace FarmeORT.Models.Battles;

public sealed record BattleSummaryResponse(
    int Id,
    int TournamentId,
    int Round,
    BattleStatus Status,
    IReadOnlyList<BattlePlayerResponse> Participants,
    int? CurrentPlayerId)
{
    // CurrentPlayerId es null fuera de Pending: ya nadie puede lanzar.
    public static BattleSummaryResponse FromEntity(BattleDetail detail) => new(
        detail.Battle.Id, detail.TournamentId, detail.Round, detail.Battle.Status,
        detail.Battle.Participants
            .Select(participant => BattlePlayerResponse.FromEntity(participant, detail.Battle.Winner)).ToList(),
        detail.Battle.Status == BattleStatus.Pending ? detail.Battle.CurrentParticipant.Registration.Player.Id : null);
}