using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.SkillImporters.Xml;

public sealed class XmlSkillImporter : ISkillImporter
{
    public string Name => "XML";

    public IReadOnlyList<ImporterParameter> Parameters { get; } = [];

    public IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments) => [];
}