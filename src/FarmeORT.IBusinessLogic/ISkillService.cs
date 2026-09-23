using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface ISkillService
{
    Skill Create(Skill skill);

    Skill GetById(int id);
}