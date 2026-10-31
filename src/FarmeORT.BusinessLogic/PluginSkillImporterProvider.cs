using FarmeORT.IBusinessLogic;
using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.BusinessLogic;

public sealed class PluginSkillImporterProvider(string pluginsPath) : ISkillImporterProvider
{
    public IReadOnlyList<ISkillImporter> GetImporters() => [];
}
