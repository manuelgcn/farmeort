using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface IEloRuleRepository
{
    EloRule Add(EloRule rule);
}
