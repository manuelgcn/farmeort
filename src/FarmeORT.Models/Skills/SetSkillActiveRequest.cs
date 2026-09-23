using FarmeORT.Exceptions;

namespace FarmeORT.Models.Skills;

public sealed record SetSkillActiveRequest(bool? IsActive)
{
    public bool ToIsActive() =>
        IsActive ?? throw new ValidationException("El estado de la skill es requerido: isActive debe ser true o false.");
}