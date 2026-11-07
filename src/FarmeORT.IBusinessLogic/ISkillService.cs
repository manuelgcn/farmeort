using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface ISkillService
{
    Skill Create(Skill skill);

    // Sin importerName es un alta manual; con él, una importada.
    Skill Create(SkillCreation creation, User responsibleUser, string? importerName);

    Skill Update(int id, Skill changes, User responsibleUser);

    Skill SetActive(int id, bool isActive, User responsibleUser);

    Skill GetById(int id);

    IEnumerable<Skill> GetAll(SkillFilter filter);
}