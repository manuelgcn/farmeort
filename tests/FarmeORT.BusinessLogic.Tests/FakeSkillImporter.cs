using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.BusinessLogic.Tests;

// Lo carga PluginSkillImporterProviderTests copiando este assembly a una carpeta de plugins.
public sealed class FakeSkillImporter : ISkillImporter
{
    public const string ImporterName = "Fake";

    public string Name => ImporterName;

    public IReadOnlyList<ImporterParameter> Parameters { get; } =
        [new ImporterParameter("path", "Ruta del archivo", ImporterParameterType.Text, Required: true)];

    public IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments) =>
        [new ImportedSkill("FIRE1", "Bola de fuego", "Lanza una bola de fuego", "Ataque", "3")];
}

// Sin constructor vacío: el proveedor no sabe instanciarlo y lo tiene que ignorar.
public sealed class FakeSkillImporterWithoutParameterlessConstructor(string name) : ISkillImporter
{
    public string Name => name;

    public IReadOnlyList<ImporterParameter> Parameters { get; } = [];

    public IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments) => [];
}