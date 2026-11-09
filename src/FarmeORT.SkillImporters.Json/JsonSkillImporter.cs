using System.Text.Json;

using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.SkillImporters.Json;

public sealed class JsonSkillImporter : ISkillImporter
{
    public string Name => "JSON";

    public IReadOnlyList<ImporterParameter> Parameters { get; } = [];

    public IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments)
    {
        using var file = Open(arguments["path"]);
        try
        {
            using var document = JsonDocument.Parse(file);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                throw new SkillImportSourceException("El archivo debe contener una lista de skills.");
            }

            return document.RootElement.EnumerateArray().Select(ToSkill).ToList();
        }
        catch (JsonException exception)
        {
            throw new SkillImportSourceException("El archivo no es un JSON válido.", exception);
        }
    }

    private static FileStream Open(string path)
    {
        try
        {
            return File.OpenRead(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new SkillImportSourceException("El archivo no existe o no se puede abrir.", exception);
        }
    }

    private static ImportedSkill ToSkill(JsonElement skill) =>
        new(Text(skill, "code"), Text(skill, "name"), Text(skill, "description"), Text(skill, "category"), Text(skill, "difficulty"));

    private static string? Text(JsonElement skill, string property)
    {
        if (skill.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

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