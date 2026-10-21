using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

// Lo usan los tests de integración en lugar de EloRuleRepository. No es thread-safe; alcanza para su uso secuencial.
public sealed class InMemoryEloRuleRepository : IEloRuleRepository
{
    private readonly List<EloRule> rules = [];
    private int lastAssignedId;

    public EloRule Add(EloRule rule)
    {
        rule.Id = ++lastAssignedId;
        rules.Add(rule);

        return rule;
    }

    public EloRule? GetById(int id) => rules.FirstOrDefault(rule => rule.Id == id);

    public IEnumerable<EloRule> GetAll() => rules.ToList();

    public void Update(EloRule rule)
    {
        // La lista guarda la misma referencia que se modificó: no hay nada que persistir.
    }

    public bool ExistsByName(string name, int? excludeRuleId = null) =>
        rules.Any(rule => rule.Id != excludeRuleId && rule.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
}
