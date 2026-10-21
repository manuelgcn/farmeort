using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IEloRuleService
{
    EloRule Create(EloRule rule);

    EloRule GetById(int id);

    IEnumerable<EloRule> GetAll();
}
