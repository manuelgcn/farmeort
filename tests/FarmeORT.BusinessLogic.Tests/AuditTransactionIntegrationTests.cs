using FarmeORT.DataAccess;
using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class AuditTransactionIntegrationTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 4, 12, 0, 0, TimeSpan.Zero);
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly Mock<TimeProvider> clock = new();

    [TestInitialize]
    public void Initialize()
    {
        connection.Open();
        clock.Setup(c => c.GetUtcNow()).Returns(Now);
        using var context = NewContext();
        context.Database.EnsureCreated();
    }

    [TestCleanup]
    public void Cleanup() => connection.Dispose();

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void LoggerAndBusinessRepositoryCommitUsingTheSameTransaction(bool system)
    {
        using var context = NewContext();
        ITransactionRunner transactions = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);
        IAuditLogger logger = new AuditLogger(new AuditLogRepository(context), clock.Object, transactions);

        var skillId = transactions.Execute(() =>
        {
            var skill = new SkillRepository(context).Add(Skill());
            if (system)
            {
                logger.RecordSystem(AuditEntityType.Skill, skill.Id, "Se creó la skill.", "ImportProcess");
            }
            else
            {
                logger.Record(AuditEntityType.Skill, skill.Id, "Se creó la skill.", Actor());
            }

            return skill.Id;
        });

        using var read = NewContext();
        Assert.AreEqual(skillId, read.Skills.Single().Id);
        var log = read.AuditLogs.Single();
        Assert.AreEqual(skillId, log.EntityId);
        Assert.AreEqual(Now.UtcDateTime, log.OccurredAt);
        Assert.AreEqual(DateTimeKind.Utc, log.OccurredAt.Kind);
        Assert.AreEqual<int?>(system ? null : 7, log.ResponsibleUserId);
        Assert.AreEqual(system ? "ImportProcess" : "OriginalNickname", log.ResponsibleUser);
        Assert.IsFalse(transactions.IsActive);
    }

    [TestMethod]
    public void AuditDatabaseFailureRollsBackTheBusinessSave()
    {
        using var context = NewContext();
        context.Database.ExecuteSqlRaw("""
            CREATE TRIGGER RejectAudit BEFORE INSERT ON AuditLogs
            BEGIN SELECT RAISE(ABORT, 'Audit insert rejected'); END;
            """);
        var transactions = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);
        var logger = new AuditLogger(new AuditLogRepository(context), clock.Object, transactions);

        Assert.ThrowsExactly<DbUpdateException>(() => transactions.Execute(() =>
        {
            var skill = new SkillRepository(context).Add(Skill());
            return logger.Record(AuditEntityType.Skill, skill.Id, "Se creó la skill.", Actor());
        }));

        Assert.IsFalse(transactions.IsActive);
        Assert.IsEmpty(context.ChangeTracker.Entries());
        using var read = NewContext();
        Assert.AreEqual(0, read.Skills.Count());
        Assert.AreEqual(0, read.AuditLogs.Count());
    }

    [TestMethod]
    public void LoggerOutsideATransactionCannotFlushPendingBusinessChanges()
    {
        using var context = NewContext();
        context.Skills.Add(Skill());
        var transactions = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);
        var logger = new AuditLogger(new AuditLogRepository(context), clock.Object, transactions);

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            logger.Record(AuditEntityType.Skill, 42, "Se creó la skill.", Actor()));

        Assert.AreEqual(1, context.ChangeTracker.Entries<Skill>().Count());
        Assert.IsEmpty(context.ChangeTracker.Entries<AuditLog>());
        using var read = NewContext();
        Assert.AreEqual(0, read.Skills.Count());
        Assert.AreEqual(0, read.AuditLogs.Count());
    }

    private FarmeORTContext NewContext() =>
        new(new DbContextOptionsBuilder<FarmeORTContext>().UseSqlite(connection).Options);

    private static User Actor() =>
        new("Audit", "Actor", "actor@farmeort.local", "OriginalNickname", "hash", new DateTime(1990, 1, 1), Role.Administrator) { Id = 7 };

    private static Skill Skill() => new()
    {
        Code = "AUDIT01",
        Name = "Aura farming",
        Description = "Posar con confianza hasta que el aura sube.",
        Category = SkillCategory.Gestual,
        Difficulty = 3,
    };
}