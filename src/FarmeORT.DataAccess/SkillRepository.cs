using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

public sealed class SkillRepository(FarmeORTContext context) : ISkillRepository
{
    public Skill Add(Skill skill)
    {
        context.Skills.Add(skill);
        context.SaveChanges();
        return skill;
    }

    public Skill? GetById(int id) => context.Skills.FirstOrDefault(skill => skill.Id == id);

    public IEnumerable<Skill> GetAll(Expression<Func<Skill, bool>> predicate) =>
        context.Skills.Where(predicate).ToList();

    public void Update(Skill skill)
    {
        context.Skills.Update(skill);
        context.SaveChanges();
    }

    public bool ExistsByCode(string code, int? excludeSkillId = null)
    {
        var normalizedCode = code.ToUpperInvariant();
        return context.Skills.Any(skill => skill.Id != excludeSkillId && skill.Code.ToUpper() == normalizedCode);
    }
}
