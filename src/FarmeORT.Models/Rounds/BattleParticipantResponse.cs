using FarmeORT.Domain;

namespace FarmeORT.Models.Rounds;

public sealed record BattleParticipantResponse(int RegistrationId, int PlayerId, string Nickname, int EloBefore, bool PlaysFirst)
{
    public static BattleParticipantResponse FromEntity(BattleParticipant participant) => new(
        participant.Registration.Id, participant.Registration.Player.Id, participant.Registration.Player.Nickname,
        participant.EloBefore, participant.PlaysFirst);
}
