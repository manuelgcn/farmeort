using System.Linq.Expressions;

using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface ISkillRepository
{
    Skill Add(Skill skill);

    Skill? GetById(int id);

    IEnumerable<Skill> GetAll(Expression<Func<Skill, bool>> predicate);

    void Update(Skill skill);

    bool ExistsByCode(string code, int? excludeSkillId = null);
}