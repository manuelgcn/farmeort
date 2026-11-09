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
        using var file = Open(arguments["path"]);
        try
        {
            // Sin DTD no hay entidades externas (XXE) ni expansiones de entidades.
            using var reader = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
            var root = XDocument.Load(reader).Root!;
            if (root.Name != "skills")
            {
                throw new SkillImportSourceException("La raíz del archivo debe ser <skills>, con un <skill> por skill.");
            }

            return root.Elements("skill").Select(ToSkill).ToList();
        }
        catch (XmlException exception)
        {
            throw new SkillImportSourceException("El archivo no es un XML válido.", exception);
        }
    }

    // File.OpenRead y no XDocument.Load(path), que toma la ruta como URI y puede descargar por HTTP.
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

    private static ImportedSkill ToSkill(XElement skill) =>
        new(
            (string?)skill.Element("code"),
            (string?)skill.Element("name"),
            (string?)skill.Element("description"),
            (string?)skill.Element("category"),
            (string?)skill.Element("difficulty"));
}