using FarmeORT.Exceptions;

namespace FarmeORT.Models.Tournaments;

public sealed record SetMandatorySkillsRequest(List<int>? SkillIds)
{
    public List<int> ToSkillIds() =>
        SkillIds ?? throw new ValidationException("Las skills obligatorias son requeridas: skillIds, de 0 a 2 ids.");
}
