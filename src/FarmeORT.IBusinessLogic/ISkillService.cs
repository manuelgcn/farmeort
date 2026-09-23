using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface ISkillService
{
    Skill GetById(int id);
}