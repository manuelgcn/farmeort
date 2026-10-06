using FarmeORT.Domain;

namespace FarmeORT.Models.Battles;

public sealed record TurnResponse(int TurnNumber, int PlayerId, int SkillId, BattleStatus BattleStatus, int? NextPlayerId)
{
    public static TurnResponse FromEntity(Battle battle)
    {
        var turn = battle.Turns[^1];

        return new TurnResponse(turn.Number, turn.Player.Id, turn.Skill.Id, battle.Status,
            battle.Status == BattleStatus.Pending ? battle.CurrentParticipant.Registration.Player.Id : null);
    }
}
