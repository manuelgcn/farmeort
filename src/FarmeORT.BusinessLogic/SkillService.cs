using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class SkillService(ISkillRepository repository) : ISkillService
{
    public Skill Create(Skill skill)
    {
        EnsureCodeIsAvailable(skill.Code);

        return repository.Add(skill);
    }

    public Skill Update(int id, Skill changes)
    {
        var skill = GetById(id);
        EnsureCodeIsAvailable(changes.Code, excludeSkillId: id);

        ReplaceAttributes(skill, changes);
        repository.Update(skill);

        return skill;
    }

    public Skill SetActive(int id, bool isActive)
    {
        var skill = GetById(id);

        if (isActive)
        {
            skill.Activate();
        }
        else
        {
            skill.Deactivate();
        }

        repository.Update(skill);

        return skill;
    }

    public Skill GetById(int id) =>
        repository.GetById(id) ?? throw new SkillNotFoundException($"No existe una skill con id {id}.");

    public IEnumerable<Skill> GetAll(SkillFilter filter) => repository.GetAll(MatchesFilter(filter));

    // Un filtro nulo no restringe. Ojo en OD2-36: EF Core no traduce Contains con StringComparison;
    // con la collation case-insensitive por defecto de SQL Server alcanza con Contains(filter.Name).
    private static Expression<Func<Skill, bool>> MatchesFilter(SkillFilter filter) => skill =>
        (filter.IsActive == null || skill.IsActive == filter.IsActive) &&
        (filter.Category == null || skill.Category == filter.Category) &&
        (filter.Difficulty == null || skill.Difficulty == filter.Difficulty) &&
        (filter.Name == null || skill.Name.Contains(filter.Name, StringComparison.OrdinalIgnoreCase));

    private void EnsureCodeIsAvailable(string code, int? excludeSkillId = null)
    {
        if (repository.ExistsByCode(code, excludeSkillId))
        {
            throw new SkillCodeAlreadyExistsException($"Ya existe una skill con el código '{code}'.");
        }
    }

    private static void ReplaceAttributes(Skill skill, Skill changes)
    {
        skill.Code = changes.Code;
        skill.Name = changes.Name;
        skill.Description = changes.Description;
        skill.Category = changes.Category;
        skill.Difficulty = changes.Difficulty;
    }
}