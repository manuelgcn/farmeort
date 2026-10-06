using FarmeORT.Domain;
using FarmeORT.Models.Skills;

namespace FarmeORT.Models.Battles;

public sealed record BattleTurnResponse(int TurnNumber, int PlayerId, string Nickname, SkillResponse Skill, DateTime CastAt)
{
    public static BattleTurnResponse FromEntity(BattleTurn turn) => new(
        turn.Number, turn.Player.Id, turn.Player.Nickname, SkillResponse.FromEntity(turn.Skill), turn.CastAt);
}
