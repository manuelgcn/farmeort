using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class EloRuleService(IEloRuleRepository repository) : IEloRuleService
{
    public EloRule Create(EloRule rule) => repository.Add(rule);
}
