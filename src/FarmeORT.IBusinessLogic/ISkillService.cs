using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface ISkillService
{
    Skill Create(Skill skill);

    Skill Update(int id, Skill changes);

    Skill SetActive(int id, bool isActive);

    Skill GetById(int id);

    IEnumerable<Skill> GetAll(SkillFilter filter);
}