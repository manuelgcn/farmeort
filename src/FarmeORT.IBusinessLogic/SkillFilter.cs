using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public sealed record SkillFilter(
    bool? IsActive = null,
    SkillCategory? Category = null,
    int? Difficulty = null,
    string? Name = null);