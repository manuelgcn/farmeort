using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.BusinessLogic;

public sealed class SkillImportService(ISkillImporterProvider provider, ISkillService skills) : ISkillImportService
{
    public IReadOnlyList<ISkillImporter> GetImporters() => provider.GetImporters();

    public SkillImportResult Import(string importerName, IReadOnlyDictionary<string, string> arguments, User responsibleUser) =>
        throw new NotImplementedException();
}
