using FarmeORT.Domain;

namespace FarmeORT.Models.Rounds;

public sealed record BattleResponse(int Id, BattleStatus Status, IReadOnlyList<BattleParticipantResponse> Participants)
{
    public static BattleResponse FromEntity(Battle battle) => new(
        battle.Id, battle.Status, battle.Participants.Select(BattleParticipantResponse.FromEntity).ToList());
}
