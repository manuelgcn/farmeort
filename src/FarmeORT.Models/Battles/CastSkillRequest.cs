using FarmeORT.Exceptions;

namespace FarmeORT.Models.Battles;

public sealed record CastSkillRequest(int? SkillId)
{
    public int ToSkillId() =>
        SkillId ?? throw new ValidationException("La skill a lanzar es requerida: skillId.");
}
