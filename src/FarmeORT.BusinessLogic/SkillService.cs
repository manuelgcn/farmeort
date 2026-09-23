using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class SkillService(ISkillRepository repository)
{
    public Skill Create(Skill skill) => repository.Add(skill);
}