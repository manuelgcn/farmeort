using FarmeORT.Domain;

namespace FarmeORT.Models.Skills;

public sealed record SkillResponse(
    int Id,
    string Code,
    string Name,
    string Description,
    SkillCategory Category,
    int Difficulty,
    bool IsActive)
{
    public static SkillResponse FromEntity(Skill skill) => new(
        skill.Id,
        skill.Code,
        skill.Name,
        skill.Description,
        skill.Category,
        skill.Difficulty,
        skill.IsActive);
}