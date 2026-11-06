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

    [TestMethod]
    public void ImportRejectsOneSkillWithItsReasonAndContinues()
    {
        SourceContains(Item("BAD"), Item("TAKEN1"), Item("AURA01"));
        var invalid = new SkillCreation("BAD", "Aura farming", Description, SkillCategory.Gestual, 3);
        var taken = new SkillCreation("TAKEN1", "Aura farming", Description, SkillCategory.Gestual, 3);
        skills.Setup(s => s.Create(invalid, responsible, ImporterName)).Throws(new ValidationException("Código inválido."));
        skills.Setup(s => s.Create(taken, responsible, ImporterName)).Throws(new SkillCodeAlreadyExistsException("Código repetido."));

        var result = service.Import(ImporterName, PathArgument, responsible);

        Assert.AreEqual(1, result.Imported);
        CollectionAssert.AreEqual(
            new[] { new RejectedSkill(1, "BAD", "Código inválido."), new RejectedSkill(2, "TAKEN1", "Código repetido.") },
            result.Rejected.ToList());
    }

    [TestMethod]
    public void ImportStopsOnAFailureThatIsNotARejection()
    {
        SourceContains(Item("AURA01"), Item("AURA02"));
        skills.Setup(s => s.Create(It.IsAny<SkillCreation>(), responsible, ImporterName)).Throws(new InvalidOperationException("Sin conexión."));

        Assert.ThrowsExactly<InvalidOperationException>(() => service.Import(ImporterName, PathArgument, responsible));

        skills.Verify(s => s.Create(It.IsAny<SkillCreation>(), responsible, ImporterName), Times.Once);
    }

    [TestMethod]
    [DataRow("1")]
    [DataRow("Gestual, Vocal")]
    [DataRow("Ataque")]
    [DataRow(null)]
    public void ImportOnlyAcceptsACategoryByItsName(string? category)
    {
        SourceContains(Item("AURA01", category));

        service.Import(ImporterName, PathArgument, responsible);

        skills.Verify(s => s.Create(It.Is<SkillCreation>(c => c.Category == null), responsible, ImporterName), Times.Once);
    }

    [TestMethod]
    [DataRow("baile", SkillCategory.Baile)]
    [DataRow("  Vocal ", SkillCategory.Vocal)]
    public void ImportIgnoresCaseAndSurroundingSpacesOfTheCategory(string category, SkillCategory expected)
    {
        SourceContains(Item("AURA01", category));

        service.Import(ImporterName, PathArgument, responsible);

        skills.Verify(s => s.Create(It.Is<SkillCreation>(c => c.Category == expected), responsible, ImporterName), Times.Once);
    }

    [TestMethod]
    [DataRow("alta")]
    [DataRow("3,5")]
    [DataRow(null)]
    public void ImportTreatsANonIntegerDifficultyAsMissing(string? difficulty)
    {
        SourceContains(Item("AURA01", difficulty: difficulty));

        service.Import(ImporterName, PathArgument, responsible);

        skills.Verify(s => s.Create(It.Is<SkillCreation>(c => c.Difficulty == null), responsible, ImporterName), Times.Once);
    }

    [TestMethod]
    public void ImportWithAnUnreadableSourceThrowsWithTheReasonOfTheImporter()
    {
        importer.Setup(i => i.Import(PathArgument)).Throws(new SkillImportSourceException("El archivo no existe."));

        var exception = Assert.ThrowsExactly<SkillImportSourceUnreadableException>(() => service.Import(ImporterName, PathArgument, responsible));

        StringAssert.Contains(exception.Message, "Json");
        StringAssert.Contains(exception.Message, "El archivo no existe.");
    }

    [TestMethod]
    public void ImportLetsABugOfTheImporterGoUp()
    {
        importer.Setup(i => i.Import(PathArgument)).Throws(new NullReferenceException());

        Assert.ThrowsExactly<NullReferenceException>(() => service.Import(ImporterName, PathArgument, responsible));
    }

    [TestMethod]
    public void ImportRejectsANullItemOfTheImporter()
    {
        SourceContains(null!, Item("AURA01"));
        skills.Setup(s => s.Create(new SkillCreation(null, null, null, null, null), responsible, ImporterName))
            .Throws(new ValidationException("Falta el código."));

        var result = service.Import(ImporterName, PathArgument, responsible);

        Assert.AreEqual(1, result.Imported);
        CollectionAssert.AreEqual(new[] { new RejectedSkill(1, null, "Falta el código.") }, result.Rejected.ToList());
    }

    [TestMethod]
    public void ImportWithANullListOfTheImporterImportsNothing()
    {
        importer.Setup(i => i.Import(PathArgument)).Returns((IReadOnlyList<ImportedSkill>)null!);

        var result = service.Import(ImporterName, PathArgument, responsible);

        Assert.AreEqual(0, result.Imported);
        Assert.IsEmpty(result.Rejected);
    }

    private void SourceContains(params ImportedSkill[] items) =>
        importer.Setup(i => i.Import(It.IsAny<IReadOnlyDictionary<string, string>>())).Returns(items);

    private static ImportedSkill Item(string? code, string? category = "Gestual", string? difficulty = "3") =>
        new(code, "Aura farming", Description, category, difficulty);
}
