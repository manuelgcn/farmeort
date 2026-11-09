using System.Text;

using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.SkillImporters.Json.Tests;

[TestClass]
public sealed class JsonSkillImporterTests
{
    private readonly string path = Path.Combine(Path.GetTempPath(), $"farmeort-skills-{Guid.NewGuid()}.json");

    [TestCleanup]
    public void DeleteFile() => File.Delete(path);

    // La UI arma el formulario con esto; el nombre va en la URL y en la auditoría.
    [TestMethod]
    public void DeclaresItsNameAndRequiredPathParameter()
    {
        var importer = new JsonSkillImporter();

        Assert.AreEqual("JSON", importer.Name);
        Assert.AreEqual(
            new ImporterParameter("path", "Ruta del archivo JSON en el servidor", ImporterParameterType.Text, Required: true),
            importer.Parameters.Single());
    }

    [TestMethod]
    public void ValidFileReturnsItsSkillsInOrder()
    {
        File.WriteAllText(path, """
            [
              { "code": "FIRE1", "name": "Bola de fuego", "description": "Lanza una bola de fuego al rival.", "category": "Gestual", "difficulty": "3" },
              { "code": "WAVE1", "name": "Ola vocal", "description": "Un grito que avanza como una ola.", "category": "Vocal", "difficulty": "2" }
            ]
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

    // El Bloc de notas de Windows guarda en UTF-8 con BOM.
    [TestMethod]
    public void Utf8FileWithBomKeepsAccents()
    {
        File.WriteAllText(path, """[ { "name": "Pirueta eléctrica" } ]""", new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        var skill = Import().Single();

        Assert.AreEqual("Pirueta eléctrica", skill.Name);
    }

    // ImportedSkill trae todo como texto: el número lo valida el alta de 2.2, no el importador.
    [TestMethod]
    public void NumericDifficultyIsReadAsText()
    {
        File.WriteAllText(path, """[ { "code": "FIRE1", "difficulty": 3 } ]""");

        var skill = Import().Single();

        Assert.AreEqual("3", skill.Difficulty);
    }

    // El importador no rechaza: el alta de 2.2 rechaza la skill con el motivo del campo que falta.
    [TestMethod]
    public void MissingFieldsAreReturnedAsNull()
    {
        File.WriteAllText(path, """[ { "code": "FIRE1" } ]""");

        var skill = Import().Single();

        Assert.AreEqual(new ImportedSkill("FIRE1", null, null, null, null), skill);
    }

    // Con el texto crudo, ["a","b"] llegaría al alta como un nombre válido de 9 caracteres.
    [TestMethod]
    public void ValuesThatAreNotTextOrNumberAreReturnedAsNull()
    {
        File.WriteAllText(path, """
            [ { "code": null, "name": ["Bola", "de fuego"], "description": { "text": "Lanza una bola de fuego al rival." }, "category": true } ]
            """);

        var skill = Import().Single();

        Assert.AreEqual(new ImportedSkill(null, null, null, null, null), skill);
    }

    [TestMethod]
    public void PropertyNamesIgnoreCase()
    {
        File.WriteAllText(path, """[ { "Code": "FIRE1", "NAME": "Bola de fuego" } ]""");

        var skill = Import().Single();

        Assert.AreEqual(new ImportedSkill("FIRE1", "Bola de fuego", null, null, null), skill);
    }

    [TestMethod]
    public void MalformedFileThrowsSourceException()
    {
        File.WriteAllText(path, """[ { "code": "FIRE1", """);

        Assert.ThrowsExactly<SkillImportSourceException>(Import);
    }

    [TestMethod]
    public void RootThatIsNotAListThrowsSourceException()
    {
        File.WriteAllText(path, """{ "skills": [] }""");

        Assert.ThrowsExactly<SkillImportSourceException>(Import);
    }

    // La importación no es todo o nada: el elemento llega al alta sin datos y se rechaza en su posición.
    [TestMethod]
    public void ElementThatIsNotAnObjectIsReturnedWithoutData()
    {
        File.WriteAllText(path, """[ { "code": "FIRE1" }, 42 ]""");

        var skills = Import();

        Assert.AreEqual(new ImportedSkill(null, null, null, null, null), skills[1]);
    }

    [TestMethod]
    public void MissingFileThrowsSourceException()
    {
        Assert.ThrowsExactly<SkillImportSourceException>(Import);
    }

    [TestMethod]
    public void FileInMissingFolderThrowsSourceException()
    {
        var importer = new JsonSkillImporter();

        Assert.ThrowsExactly<SkillImportSourceException>(() => importer.Import(
            new Dictionary<string, string> { ["path"] = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}", "skills.json") }));
    }

    // Sin la barra final: con ella, Windows lanza DirectoryNotFoundException y no UnauthorizedAccessException.
    [TestMethod]
    public void FolderInsteadOfFileThrowsSourceException()
    {
        var importer = new JsonSkillImporter();

        Assert.ThrowsExactly<SkillImportSourceException>(() =>
            importer.Import(new Dictionary<string, string> { ["path"] = Path.GetDirectoryName(path)! }));
    }

    // Un "\u0000" en el JSON del pedido pasa la validación de argumento obligatorio y File.OpenRead lanza ArgumentException.
    [TestMethod]
    public void PathWithInvalidCharacterThrowsSourceException()
    {
        var importer = new JsonSkillImporter();

        Assert.ThrowsExactly<SkillImportSourceException>(() =>
            importer.Import(new Dictionary<string, string> { ["path"] = "skills\0.json" }));
    }

    private IReadOnlyList<ImportedSkill> Import() =>
        new JsonSkillImporter().Import(new Dictionary<string, string> { ["path"] = path });
}