using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

public sealed class EloRuleRepository(FarmeORTContext context) : IEloRuleRepository
{
    public EloRule Add(EloRule rule)
    {
        context.EloRules.Add(rule);
        context.SaveChanges();
        return rule;
    }

    public EloRule? GetById(int id) => context.EloRules.FirstOrDefault(rule => rule.Id == id);

    public IEnumerable<EloRule> GetAll() => context.EloRules.ToList();

    public void Update(EloRule rule)
    {
        context.EloRules.Update(rule);
        context.SaveChanges();
    }

    public bool ExistsByName(string name, int? excludeRuleId = null)
    {
        var normalizedName = name.ToUpperInvariant();
        return context.EloRules.Any(rule => rule.Id != excludeRuleId && rule.Name.ToUpper() == normalizedName);
    }
}
