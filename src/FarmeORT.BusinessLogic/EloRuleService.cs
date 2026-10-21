using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class EloRuleService(IEloRuleRepository repository) : IEloRuleService
{
    public EloRule Create(EloRule rule)
    {
        EnsureNameIsAvailable(rule.Name);

        return repository.Add(rule);
    }

    private void EnsureNameIsAvailable(string name, int? excludeRuleId = null)
    {
        if (repository.ExistsByName(name, excludeRuleId))
        {
            throw new EloRuleNameAlreadyExistsException($"Ya existe una regla de ELO con el nombre '{name}'.");
        }
    }
}
