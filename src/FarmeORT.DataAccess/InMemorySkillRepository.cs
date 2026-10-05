using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

// Lo usan los tests de integración en lugar de SkillRepository. No es thread-safe; alcanza para su uso secuencial.
public sealed class InMemorySkillRepository : ISkillRepository
{
    private readonly List<Skill> skills = [];
    private int lastAssignedId;

    public Skill Add(Skill skill)
    {
        skill.Id = ++lastAssignedId;
        skills.Add(skill);

        return skill;
    }

    public Skill? GetById(int id) => skills.FirstOrDefault(skill => skill.Id == id);

    public IEnumerable<Skill> GetAll(Expression<Func<Skill, bool>> predicate) =>
        skills.AsQueryable().Where(predicate).ToList();

    public void Update(Skill skill)
    {
        // La lista guarda la misma referencia que se modificó: no hay nada que persistir.
    }

    public bool ExistsByCode(string code, int? excludeSkillId = null) =>
        skills.Any(skill =>
            skill.Id != excludeSkillId && skill.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
}