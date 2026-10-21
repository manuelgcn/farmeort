using FarmeORT.Domain;

namespace FarmeORT.Models.EloRules;

public sealed record EloRuleRequest(string? Name, int? KFactor)
{
    public EloRule ToEntity() => new()
    {
        Name = Name!,
        KFactor = KFactor.GetValueOrDefault(),
    };
}
