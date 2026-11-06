using FarmeORT.Domain;
using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.IBusinessLogic;

public interface ISkillImportService
{
    IReadOnlyList<ISkillImporter> GetImporters();

    SkillImportResult Import(string importerName, IReadOnlyDictionary<string, string> arguments, User responsibleUser);
}
