using System.Text;

using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.SkillImporters.Xml.Tests;

[TestClass]
public sealed class XmlSkillImporterTests
{
    private readonly string path = Path.Combine(Path.GetTempPath(), $"farmeort-skills-{Guid.NewGuid()}.xml");

    [TestCleanup]
    public void DeleteFile() => File.Delete(path);

    // La UI arma el formulario con esto; el nombre va en la URL y en la auditoría.
    [TestMethod]
    public void DeclaresItsNameAndRequiredPathParameter()
    {
        var importer = new XmlSkillImporter();

        Assert.AreEqual("XML", importer.Name);
        Assert.AreEqual(
            new ImporterParameter("path", "Ruta del archivo XML en el servidor", ImporterParameterType.Text, Required: true),
            importer.Parameters.Single());
    }

    [TestMethod]
    public void ValidFileReturnsItsSkillsInOrder()
    {
        File.WriteAllText(path, """
            <?xml version="1.0" encoding="utf-8"?>
            <skills>
              <skill>
                <code>FIRE1</code>
                <name>Bola de fuego</name>
                <description>Lanza una bola de fuego al rival.</description>
                <category>Gestual</category>
                <difficulty>3</difficulty>
              </skill>
              <skill>
                <code>WAVE1</code>
                <name>Ola vocal</name>
                <description>Un grito que avanza como una ola.</description>
                <category>Vocal</category>
                <difficulty>2</difficulty>
              </skill>
            </skills>
            """);

        var skills = Import();

        CollectionAssert.AreEqual(
            new[]
            {
                new ImportedSkill("FIRE1", "Bola de fuego", "Lanza una bola de fuego al rival.", "Gestual", "3"),
                new ImportedSkill("WAVE1", "Ola vocal", "Un grito que avanza como una ola.", "Vocal", "2"),
            },
            skills.ToArray());
    }

    // Leer el stream con XmlReader respeta la codificación que declara el archivo; File.ReadAllText no la mira.
    [TestMethod]
    public void DeclaredEncodingIsRespected()
    {
        File.WriteAllText(
            path,
            """<?xml version="1.0" encoding="iso-8859-1"?><skills><skill><name>Pirueta eléctrica</name></skill></skills>""",
            Encoding.Latin1);

        var skill = Import().Single();

        Assert.AreEqual("Pirueta eléctrica", skill.Name);
    }

    // El importador no rechaza: el alta de 2.2 rechaza la skill con el motivo del campo que falta.
    [TestMethod]
    public void MissingFieldsAreReturnedAsNull()
    {
        File.WriteAllText(path, "<skills><skill><code>FIRE1</code></skill></skills>");

        var skill = Import().Single();

        Assert.AreEqual(new ImportedSkill("FIRE1", null, null, null, null), skill);
    }

    [TestMethod]
    public void MalformedFileThrowsSourceException()
    {
        File.WriteAllText(path, "<skills><skill><code>FIRE1</code></skills>");

        Assert.ThrowsExactly<SkillImportSourceException>(Import);
    }

    // Sin esta regla, otro XML cualquiera se importaría como una lista vacía, sin avisar.
    [TestMethod]
    public void RootThatIsNotSkillsThrowsSourceException()
    {
        File.WriteAllText(path, "<catalog><skill><code>FIRE1</code></skill></catalog>");

        Assert.ThrowsExactly<SkillImportSourceException>(Import);
    }

    // XDocument.Load(string) toma la ruta como URI y descarga por HTTP: el parámetro es solo un archivo del servidor.
    [TestMethod]
    public void UrlIsNotDownloaded()
    {
        Assert.ThrowsExactly<SkillImportSourceException>(() => Import("http://127.0.0.1:9/skills.xml"));
    }

    // Con DTD, una entidad externa (XXE) metería el contenido de un archivo del servidor en el catálogo público.
    [TestMethod]
    public void FileWithDtdThrowsSourceException()
    {
        File.WriteAllText(path, """
            <!DOCTYPE skills [ <!ENTITY secret "contenido de otro archivo del servidor"> ]>
            <skills><skill><description>&secret;</description></skill></skills>
            """);

        Assert.ThrowsExactly<SkillImportSourceException>(Import);
    }

    [TestMethod]
    public void MissingFileThrowsSourceException()
    {
        Assert.ThrowsExactly<SkillImportSourceException>(Import);
    }

    [TestMethod]
    public void FileInMissingFolderThrowsSourceException()
    {
        Assert.ThrowsExactly<SkillImportSourceException>(() =>
            Import(Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}", "skills.xml")));
    }

    // Sin la barra final: con ella, Windows lanza DirectoryNotFoundException y no UnauthorizedAccessException.
    [TestMethod]
    public void FolderInsteadOfFileThrowsSourceException()
    {
        Assert.ThrowsExactly<SkillImportSourceException>(() => Import(Path.GetDirectoryName(path)!));
    }

    // Un "\u0000" en el JSON del pedido pasa la validación de argumento obligatorio y File.OpenRead lanza ArgumentException.
    [TestMethod]
    public void PathWithInvalidCharacterThrowsSourceException()
    {
        Assert.ThrowsExactly<SkillImportSourceException>(() => Import("skills\0.xml"));
    }

    private IReadOnlyList<ImportedSkill> Import() => Import(path);

    private static IReadOnlyList<ImportedSkill> Import(string path) =>
        new XmlSkillImporter().Import(new Dictionary<string, string> { ["path"] = path });
}