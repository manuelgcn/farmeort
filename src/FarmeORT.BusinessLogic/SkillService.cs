using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class SkillService(ISkillRepository repository)
{
    public Skill Create(Skill skill)
    {
        if (repository.ExistsByCode(skill.Code))
        {
            throw new SkillCodeAlreadyExistsException($"Ya existe una skill con el código '{skill.Code}'.");
        }

        return repository.Add(skill);
    }

    public Skill Update(int id, Skill changes)
    {
        var skill = GetById(id);

        if (repository.ExistsByCode(changes.Code, excludeSkillId: id))
        {
            throw new SkillCodeAlreadyExistsException($"Ya existe una skill con el código '{changes.Code}'.");
        }

        skill.Code = changes.Code;
        skill.Name = changes.Name;
        skill.Description = changes.Description;
        skill.Category = changes.Category;
        skill.Difficulty = changes.Difficulty;
        repository.Update(skill);

        return skill;
    }

    public Skill GetById(int id) =>
        repository.GetById(id) ?? throw new SkillNotFoundException($"No existe una skill con id {id}.");
}