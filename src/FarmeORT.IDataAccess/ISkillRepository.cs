using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface ISkillRepository
{
    Skill Add(Skill skill);

    bool ExistsByCode(string code);
}