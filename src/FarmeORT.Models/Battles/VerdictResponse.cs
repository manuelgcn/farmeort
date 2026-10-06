using FarmeORT.Domain;

namespace FarmeORT.Models.Battles;

public sealed record VerdictResponse(
    int Id,
    BattleStatus Status,
    DateTime? FinishedAt,
    string? VerdictComment,
    IReadOnlyList<VerdictParticipantResponse> Participants)
{
    public static VerdictResponse FromEntity(Battle battle) => new(
        battle.Id, battle.Status, battle.FinishedAt, battle.VerdictComment,
        battle.Participants.Select(participant => VerdictParticipantResponse.FromEntity(participant, battle.Winner))
            .ToList());
}
