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
        using var document = JsonDocument.Parse(file);
        return document.RootElement.EnumerateArray().Select(ToSkill).ToList();
    }

    private static ImportedSkill ToSkill(JsonElement skill) =>
        new(Text(skill, "code"), Text(skill, "name"), Text(skill, "description"), Text(skill, "category"), Text(skill, "difficulty"));

    private static string? Text(JsonElement skill, string property)
    {
        // Sin la propiedad, FirstOrDefault da un valor Undefined, que cae en null.
        var value = skill.EnumerateObject()
            .FirstOrDefault(candidate => candidate.Name.Equals(property, StringComparison.OrdinalIgnoreCase))
            .Value;

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        };
    }
}