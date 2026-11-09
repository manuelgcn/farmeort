using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.SkillImporters.Json;

public sealed class JsonSkillImporter : ISkillImporter
{
    public string Name => "JSON";

    public IReadOnlyList<ImporterParameter> Parameters { get; } = [];

    public IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments) => [];
}