using FarmeORT.Exceptions;

namespace FarmeORT.Models.PlayerSkills;

public sealed record AddPlayerSkillRequest(int? SkillId, int? Level, DateTime? DeclarationDate)
{
    public int ToSkillId() =>
        SkillId ?? throw new ValidationException("La skill es requerida: skillId.");

    public int ToLevel() =>
        Level ?? throw new ValidationException("El nivel de dominio es requerido: level.");

    public DateTime ToDeclarationDate() =>
        DeclarationDate ?? throw new ValidationException("La fecha de declaración es requerida: declarationDate.");
}
