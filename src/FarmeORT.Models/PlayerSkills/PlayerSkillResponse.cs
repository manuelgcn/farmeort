using FarmeORT.Domain;

namespace FarmeORT.Models.PlayerSkills;

public sealed record PlayerSkillResponse(int SkillId, int Level, DateTime DeclarationDate)
{
    public static PlayerSkillResponse FromEntity(PlayerSkill declaration) => new(
        declaration.Skill.Id, declaration.Level, declaration.DeclarationDate);
}
