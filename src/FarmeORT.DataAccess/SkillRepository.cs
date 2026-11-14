using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IDataAccess;

using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess;

public sealed class SkillRepository(FarmeORTContext context) : ISkillRepository
{
    public Skill Add(Skill skill)
    {
        context.Skills.Add(skill);
        SaveChanges(skill);
        return skill;
    }

    public Skill? GetById(int id) => context.Skills.FirstOrDefault(skill => skill.Id == id);

    public IEnumerable<Skill> GetAll(Expression<Func<Skill, bool>> predicate) =>
        context.Skills.Where(predicate).ToList();

    public void Update(Skill skill)
    {
        context.Skills.Update(skill);
        SaveChanges(skill);
    }

    public bool ExistsByCode(string code, int? excludeSkillId = null)
    {
        var normalizedCode = code.ToUpperInvariant();
        return context.Skills.Any(skill => skill.Id != excludeSkillId && skill.Code.ToUpper() == normalizedCode);
    }

    // Dos pedidos simultáneos pueden pasar el chequeo del servicio; el índice único rechaza al segundo.
    private void SaveChanges(Skill skill)
    {
        try
        {
            context.SaveChanges();
        }
        catch (DbUpdateException) when (ExistsByCode(skill.Code, skill.Id))
        {
            throw new SkillCodeAlreadyExistsException($"Ya existe una skill con el código '{skill.Code}'.");
        }
    }
}
