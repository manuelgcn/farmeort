using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.IBusinessLogic;

public interface ISkillImporterProvider
{
    IReadOnlyList<ISkillImporter> GetImporters();
}
