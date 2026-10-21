using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface IEloRuleRepository
{
    EloRule Add(EloRule rule);

    EloRule? GetById(int id);

    IEnumerable<EloRule> GetAll();

    void Update(EloRule rule);

    bool ExistsByName(string name, int? excludeRuleId = null);
}
