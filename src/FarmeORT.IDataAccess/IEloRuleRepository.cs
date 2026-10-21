using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface IEloRuleRepository
{
    EloRule Add(EloRule rule);

    bool ExistsByName(string name, int? excludeRuleId = null);
}
