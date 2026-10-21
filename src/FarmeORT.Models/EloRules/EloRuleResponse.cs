using FarmeORT.Domain;

namespace FarmeORT.Models.EloRules;

public sealed record EloRuleResponse(int Id, string Name, int KFactor)
{
    public static EloRuleResponse FromEntity(EloRule rule) => new(rule.Id, rule.Name, rule.KFactor);
}
