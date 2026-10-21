using FarmeORT.Domain;
using FarmeORT.Exceptions;

namespace FarmeORT.Models.EloRules;

public sealed record EloRuleRequest(string? Name, int? KFactor)
{
    // El nombre faltante llega al dominio para que lo rechace con su mensaje; K no, porque 0 es un K válido.
    public EloRule ToEntity() => new()
    {
        Name = Name!,
        KFactor = KFactor ?? throw new ValidationException("El factor K es requerido: kFactor."),
    };
}
