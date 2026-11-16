using FarmeORT.DataAccess;
using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;
using FarmeORT.SkillImporters.Abstractions;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class SkillImportPersistenceTests
{
    private const string Description = "Posar con calma absoluta mientras todo explota";

    private readonly SqliteConnection connection = new("Data Source=:memory:");

    [TestInitialize]
    public void Initialize()
    {
        connection.Open();
        using var context = NewContext();
        context.Database.EnsureCreated();
    }

    [TestCleanup]
    public void Cleanup() => connection.Dispose();

    [TestMethod]
    public void EachSkillCommitsWithItsAuditLogAndTheRejectedOnesLeaveNothing()
    {
        using var context = NewContext();
        var result = Service(context, Item("AURA01"), Item("BAD"), Item("aura01"), Item("AURA02")).Import("Fake", NoArguments, TrackedAdministrator(context));

        Assert.AreEqual(2, result.Imported);
        CollectionAssert.AreEqual(new[] { 2, 3 }, result.Rejected.Select(r => r.Position).ToList());

        using var read = NewContext();
        CollectionAssert.AreEquivalent(new[] { "AURA01", "AURA02" }, read.Skills.Select(s => s.Code).ToList());
        Assert.IsTrue(read.Skills.All(s => s.IsActive));
        var logs = read.AuditLogs.OrderBy(l => l.Id).ToList();
        Assert.HasCount(2, logs);
        Assert.AreEqual("Se importó la skill 'AURA01' con el importador 'Fake'.", logs[0].Description);
        Assert.AreEqual("ada", logs[0].ResponsibleUser);
        Assert.AreEqual(read.Skills.Single(s => s.Code == "AURA02").Id, logs[1].EntityId);
    }

    [TestMethod]
    public void AnAuditFailureRollsBackThatSkillKeepsTheCommittedOnesAndStopsTheImport()
    {
        using var context = NewContext();
        context.Database.ExecuteSqlRaw("""
            CREATE TRIGGER RejectAudit BEFORE INSERT ON AuditLogs
            WHEN NEW.Description LIKE '%AURA02%'
            BEGIN SELECT RAISE(ABORT, 'Audit insert rejected'); END;
            """);
        var service = Service(context, Item("AURA01"), Item("AURA02"), Item("AURA03"));

        Assert.ThrowsExactly<DbUpdateException>(() => service.Import("Fake", NoArguments, TrackedAdministrator(context)));

        using var read = NewContext();
        Assert.AreEqual("AURA01", read.Skills.Single().Code);
        Assert.AreEqual(1, read.AuditLogs.Count());
    }

    // Otro pedido guarda AURA02 después del chequeo del servicio: el índice único la rechaza y el lote sigue.
    [TestMethod]
    public void ACodeSavedConcurrentlyIsRejectedAndTheImportContinues()
    {
        using (var competing = NewContext())
        {
            new SkillRepository(competing).Add(new Skill { Code = "AURA02", Name = "Aura farming", Description = Description, Category = SkillCategory.Gestual, Difficulty = 3 });
        }

        using var context = NewContext();
        var staleCheck = new Mock<ISkillRepository>();
        staleCheck.Setup(r => r.ExistsByCode(It.IsAny<string>(), It.IsAny<int?>())).Returns(false);
        staleCheck.Setup(r => r.Add(It.IsAny<Skill>())).Returns((Skill skill) => new SkillRepository(context).Add(skill));

        var result = Service(context, staleCheck.Object, Item("AURA01"), Item("AURA02"), Item("AURA03"))
            .Import("Fake", NoArguments, TrackedAdministrator(context));

        Assert.AreEqual(2, result.Imported);
        var rejected = result.Rejected.Single();
        Assert.AreEqual(2, rejected.Position);
        Assert.AreEqual("Ya existe una skill con el código 'AURA02'.", rejected.Reason);
        using var read = NewContext();
        CollectionAssert.AreEquivalent(new[] { "AURA01", "AURA02", "AURA03" }, read.Skills.Select(s => s.Code).ToList());
        Assert.AreEqual(2, read.AuditLogs.Count());
    }

    private static readonly Dictionary<string, string> NoArguments = [];

    private FarmeORTContext NewContext() =>
        new(new DbContextOptionsBuilder<FarmeORTContext>().UseSqlite(connection).Options);

    private static ImportedSkill Item(string code) => new(code, "Aura farming", Description, "Gestual", "3");

    // Como el usuario que deja el filtro de autenticación: seguido por el mismo contexto de la importación.
    private static User TrackedAdministrator(FarmeORTContext context)
    {
        var administrator = new User("Ada", "Admin", "ada@farmeort.local", "ada", "hash", new DateTime(1990, 1, 1), Role.Administrator);
        context.Users.Add(administrator);
        context.SaveChanges();

        return administrator;
    }

    private static SkillImportService Service(FarmeORTContext context, params ImportedSkill[] items) =>
        Service(context, new SkillRepository(context), items);

    private static SkillImportService Service(FarmeORTContext context, ISkillRepository repository, params ImportedSkill[] items)
    {
        var importer = new Mock<ISkillImporter>();
        importer.Setup(i => i.Name).Returns("Fake");
        importer.Setup(i => i.Parameters).Returns([]);
        importer.Setup(i => i.Import(It.IsAny<IReadOnlyDictionary<string, string>>())).Returns(items);
        var provider = new Mock<ISkillImporterProvider>();
        provider.Setup(p => p.GetImporters()).Returns([importer.Object]);
        var transactions = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);
        var auditLogger = new AuditLogger(new AuditLogRepository(context), TimeProvider.System, transactions);

        return new SkillImportService(provider.Object, new SkillService(repository, transactions, auditLogger));
    }
}