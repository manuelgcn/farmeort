using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

// Temporal hasta OD2-36 (repositorios con EF Core): se registra como Singleton para que los datos
// sobrevivan entre requests de Postman. No es thread-safe; alcanza para el uso secuencial del runner.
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
        // La lista guarda la misma referencia que se modificó: no hay nada que persistir hasta OD2-36.
    }

    public bool ExistsByCode(string code, int? excludeSkillId = null) =>
        skills.Any(skill =>
            skill.Id != excludeSkillId && skill.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
}