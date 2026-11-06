using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

// Valores de un alta, todavía sin aplicar a una entidad: los faltantes los rechaza Skill con su mensaje.
public sealed record SkillCreation(
    string? Code,
    string? Name,
    string? Description,
    SkillCategory? Category,
    int? Difficulty);
