using FarmeORT.Domain;

namespace FarmeORT.Models.Battles;

public sealed record VerdictParticipantResponse(int PlayerId, string Nickname, bool IsWinner, int EloBefore, int? EloAfter)
{
    public static VerdictParticipantResponse FromEntity(BattleParticipant participant, BattleParticipant? winner) => new(
        participant.Registration.Player.Id, participant.Registration.Player.Nickname, participant == winner,
        participant.EloBefore, participant.EloAfter);
}
