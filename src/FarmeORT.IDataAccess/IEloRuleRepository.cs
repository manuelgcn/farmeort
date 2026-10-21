using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface IEloRuleRepository
{
    EloRule Add(EloRule rule);

    EloRule? GetById(int id);

    bool ExistsByName(string name, int? excludeRuleId = null);
}
