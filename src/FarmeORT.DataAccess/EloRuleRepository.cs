using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IDataAccess;

using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess;

public sealed class EloRuleRepository(FarmeORTContext context) : IEloRuleRepository
{
    public EloRule Add(EloRule rule)
    {
        context.EloRules.Add(rule);
        SaveChanges(rule);
        return rule;
    }

    public EloRule? GetById(int id) => context.EloRules.FirstOrDefault(rule => rule.Id == id);

    public IEnumerable<EloRule> GetAll() => context.EloRules.ToList();

    public void Update(EloRule rule)
    {
        context.EloRules.Update(rule);
        SaveChanges(rule);
    }

    public bool ExistsByName(string name, int? excludeRuleId = null)
    {
        var normalizedName = name.ToUpperInvariant();
        return context.EloRules.Any(rule => rule.Id != excludeRuleId && rule.Name.ToUpper() == normalizedName);
    }

    // Dos pedidos simultáneos pueden pasar el chequeo del servicio; el índice único rechaza al segundo.
    private void SaveChanges(EloRule rule)
    {
        try
        {
            context.SaveChanges();
        }
        catch (DbUpdateException) when (ExistsByName(rule.Name, rule.Id))
        {
            throw new EloRuleNameAlreadyExistsException($"Ya existe una regla de ELO con el nombre '{rule.Name}'.");
        }
    }
}