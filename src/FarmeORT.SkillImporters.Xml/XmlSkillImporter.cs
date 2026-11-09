using System.Xml;
using System.Xml.Linq;

using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.SkillImporters.Xml;

public sealed class XmlSkillImporter : ISkillImporter
{
    public string Name => "XML";

    public IReadOnlyList<ImporterParameter> Parameters { get; } = [];

    public IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments)
    {
        try
        {
            return XDocument.Load(arguments["path"]).Root!.Elements("skill").Select(ToSkill).ToList();
        }
        catch (XmlException exception)
        {
            throw new SkillImportSourceException("El archivo no es un XML válido.", exception);
        }
    }

    private static ImportedSkill ToSkill(XElement skill) =>
        new(
            (string?)skill.Element("code"),
            (string?)skill.Element("name"),
            (string?)skill.Element("description"),
            (string?)skill.Element("category"),
            (string?)skill.Element("difficulty"));
}