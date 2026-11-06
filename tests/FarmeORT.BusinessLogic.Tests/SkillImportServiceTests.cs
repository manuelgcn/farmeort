using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.SkillImporters.Abstractions;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class SkillImportServiceTests
{
    private const string ImporterName = "Json";
    private const string Description = "Posar con calma absoluta mientras todo explota";

    private static readonly Dictionary<string, string> PathArgument = new() { ["path"] = "skills.json" };

    private readonly Mock<ISkillImporterProvider> provider = new();
    private readonly Mock<ISkillService> skills = new();
    private readonly Mock<ISkillImporter> importer = new();
    private readonly User responsible =
        new("Ada", "Admin", "ada@farmeort.local", "ada", "hash", new DateTime(1990, 1, 1), Role.Administrator) { Id = 7 };

    private readonly SkillImportService service;

    public SkillImportServiceTests()
    {
        importer.Setup(i => i.Name).Returns(ImporterName);
        importer.Setup(i => i.Parameters)
            .Returns([new ImporterParameter("path", "Ruta del archivo", ImporterParameterType.Text, Required: true)]);
        provider.Setup(p => p.GetImporters()).Returns([importer.Object]);
        service = new SkillImportService(provider.Object, skills.Object);
    }

    [TestMethod]
    public void GetImportersReturnsTheImportersOfTheProvider()
    {
        var importers = service.GetImporters();

        CollectionAssert.AreEqual(new[] { importer.Object }, importers.ToList());
    }

    [TestMethod]
    public void ImportWithUnknownImporterThrowsNotFound()
    {
        Assert.ThrowsExactly<SkillImporterNotFoundException>(() => service.Import("Yaml", PathArgument, responsible));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("   ")]
    public void ImportWithoutARequiredArgumentThrowsNamingIt(string? value)
    {
        var arguments = value is null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["path"] = value };

        var exception = Assert.ThrowsExactly<ValidationException>(() => service.Import(ImporterName, arguments, responsible));

        StringAssert.Contains(exception.Message, "Ruta del archivo");
        importer.Verify(i => i.Import(It.IsAny<IReadOnlyDictionary<string, string>>()), Times.Never);
    }

    [TestMethod]
    public void ImportCreatesEachSkillWithTheResponsibleAndTheImporterName()
    {
        SourceContains(Item("AURA01"), Item("AURA02", "Meme", "5"));

        var result = service.Import(ImporterName, PathArgument, responsible);

        Assert.AreEqual(2, result.Imported);
        Assert.IsEmpty(result.Rejected);
        skills.Verify(s => s.Create(new SkillCreation("AURA01", "Aura farming", Description, SkillCategory.Gestual, 3), responsible, ImporterName), Times.Once);
        skills.Verify(s => s.Create(new SkillCreation("AURA02", "Aura farming", Description, SkillCategory.Meme, 5), responsible, ImporterName), Times.Once);
    }

    private void SourceContains(params ImportedSkill[] items) =>
        importer.Setup(i => i.Import(It.IsAny<IReadOnlyDictionary<string, string>>())).Returns(items);

    private static ImportedSkill Item(string? code, string? category = "Gestual", string? difficulty = "3") =>
        new(code, "Aura farming", Description, category, difficulty);
}
