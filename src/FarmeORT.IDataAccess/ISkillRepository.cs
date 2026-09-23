using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface ISkillRepository
{
    Skill Add(Skill skill);

    Skill? GetById(int id);

    bool ExistsByCode(string code);
}