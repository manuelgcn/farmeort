using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface ISkillService
{
    Skill Create(Skill skill);

    Skill Update(int id, Skill changes);

    Skill GetById(int id);
}