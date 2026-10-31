using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.BusinessLogic.Tests;

// Lo carga PluginSkillImporterProviderTests copiando este assembly a una carpeta de plugins.
public sealed class FakeSkillImporter : ISkillImporter
{
    public const string ImporterName = "Fake";

    public string Name => ImporterName;

    public IReadOnlyList<ImporterParameter> Parameters { get; } =
        [new ImporterParameter("path", "Ruta del archivo", ImporterParameterType.Text, Required: true)];

    public IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments) => [];
}
