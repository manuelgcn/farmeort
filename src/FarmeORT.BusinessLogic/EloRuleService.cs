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

    public EloRule Update(int id, EloRule changes)
    {
        var rule = GetById(id);
        EnsureNameIsAvailable(changes.Name, excludeRuleId: id);

        rule.Name = changes.Name;
        rule.KFactor = changes.KFactor;
        repository.Update(rule);

        return rule;
    }

    public EloRule GetById(int id) =>
        repository.GetById(id) ?? throw new EloRuleNotFoundException($"No existe una regla de ELO con id {id}.");

    public IEnumerable<EloRule> GetAll() => repository.GetAll();

    private void EnsureNameIsAvailable(string name, int? excludeRuleId = null)
    {
        if (repository.ExistsByName(name, excludeRuleId))
        {
            throw new EloRuleNameAlreadyExistsException($"Ya existe una regla de ELO con el nombre '{name}'.");
        }
    }
}
