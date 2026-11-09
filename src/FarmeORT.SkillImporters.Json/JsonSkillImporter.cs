using System.Text.Json;

using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.SkillImporters.Json;

public sealed class JsonSkillImporter : ISkillImporter
{
    public string Name => "JSON";

    public IReadOnlyList<ImporterParameter> Parameters { get; } = [];

    public IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments)
    {
        using var file = File.OpenRead(arguments["path"]);
        return JsonSerializer.Deserialize<List<ImportedSkill>>(file, JsonSerializerOptions.Web) ?? [];
    }
}