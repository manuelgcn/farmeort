namespace FarmeORT.SkillImporters.Abstractions;

// Todo como texto: las validaciones son las del alta de skills (2.2), no del importador.
public sealed record ImportedSkill(
    string? Code,
    string? Name,
    string? Description,
    string? Category,
    string? Difficulty);
