using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;

namespace FarmeORT.Models.Skills;

public sealed record SkillRequest(
    string? Code,
    string? Name,
    string? Description,
    SkillCategory? Category,
    int? Difficulty)
{
    public SkillCreation ToCreation() => new(Code, Name, Description, Category, Difficulty);

    // Los campos faltantes llegan al dominio tal cual para que Skill los rechace con su propio mensaje.
    public Skill ToEntity() => new()
    {
        Code = Code!,
        Name = Name!,
        Description = Description!,
        Category = Category.GetValueOrDefault(),
        Difficulty = Difficulty.GetValueOrDefault(),
    };
}

