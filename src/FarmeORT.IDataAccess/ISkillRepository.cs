using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface ISkillRepository
{
    Skill Add(Skill skill);

    Skill? GetById(int id);

    void Update(Skill skill);

    bool ExistsByCode(string code, int? excludeSkillId = null);
}