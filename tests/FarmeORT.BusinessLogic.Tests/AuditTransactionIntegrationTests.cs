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
    [DataRow(7, "OriginalNickname")]
    [DataRow(8, "AnotherAdmin")]
    public void LoggerAndBusinessRepositoryCommitUsingTheSameTransaction(int actorId, string actorNickname)
    {
        using var context = NewContext();
        ITransactionRunner transactions = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);
        IAuditLogger logger = new AuditLogger(new AuditLogRepository(context), clock.Object, transactions);

        var skillId = transactions.Execute(() =>
        {
            var skill = new SkillRepository(context).Add(Skill());
            logger.Record(AuditEntityType.Skill, skill.Id, "Se creó la skill.", Actor(actorId, actorNickname));

            return skill.Id;
        });

        using var read = NewContext();
        Assert.AreEqual(skillId, read.Skills.Single().Id);
        var log = read.AuditLogs.Single();
        Assert.AreEqual(skillId, log.EntityId);
        Assert.AreEqual(Now.UtcDateTime, log.OccurredAt);
        Assert.AreEqual(DateTimeKind.Utc, log.OccurredAt.Kind);
        Assert.AreEqual(actorId, log.ResponsibleUserId);
        Assert.AreEqual(actorNickname, log.ResponsibleUser);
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

    [TestMethod]
    [DataRow("create", false)]
    [DataRow("update", false)]
    [DataRow("state", false)]
    [DataRow("create", true)]
    [DataRow("update", true)]
    [DataRow("state", true)]
    public void SkillOperationsCommitOrRollbackWithTheirAudit(string operation, bool rejectAudit)
    {
        int id;
        using (var seed = NewContext())
        {
            var original = new SkillRepository(seed).Add(Skill());
            id = original.Id;
        }

        using var context = NewContext();
        if (rejectAudit)
        {
            context.Database.ExecuteSqlRaw("CREATE TRIGGER RejectSkillAudit BEFORE INSERT ON AuditLogs BEGIN SELECT RAISE(ABORT, 'Audit rejected'); END;");
        }

        var runner = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);
        var service = new SkillService(new SkillRepository(context), runner,
            new AuditLogger(new AuditLogRepository(context), clock.Object, runner));
        var changes = Skill();
        changes.Code = "OTHER113";
        changes.Name = "Aura nueva";
        Skill Execute() => operation switch
        {
            "create" => service.Create(new SkillCreation(changes.Code, changes.Name, changes.Description, changes.Category, changes.Difficulty), Actor(), null),
            "update" => service.Update(id, changes, Actor()),
            _ => service.SetActive(id, false, Actor()),
        };
        if (rejectAudit) Assert.ThrowsExactly<DbUpdateException>(() => Execute());
        else Execute();

        Assert.IsFalse(runner.IsActive);
        using var read = NewContext();
        Assert.AreEqual(rejectAudit ? 0 : 1, read.AuditLogs.Count());
        Assert.AreEqual(!rejectAudit && operation == "create" ? 2 : 1, read.Skills.Count());
        var saved = read.Skills.Single(s => s.Id == id);
        Assert.AreEqual(!rejectAudit && operation == "update" ? "Aura nueva" : "Aura farming", saved.Name);
        Assert.AreEqual(rejectAudit || operation != "state", saved.IsActive);
        if (rejectAudit) Assert.IsEmpty(context.ChangeTracker.Entries());
        else Assert.AreEqual(7, read.AuditLogs.Single().ResponsibleUserId);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void MandatorySkillsCommitOrRollbackWithAuditInsert(bool rejectAudit)
    {
        int tournamentId;
        int previousId;
        int nextId;
        var organizer = new User("Audit", "Organizer", "organizer@test.local", "OrganizerAudit",
            "hash", new DateTime(1990, 1, 1), Role.Organizer);
        using (var seed = NewContext())
        {
            seed.Users.Add(organizer);
            var previous = Skill();
            var next = Skill();
            next.Code = "NEXT113";
            seed.Skills.AddRange(previous, next);
            var rule = new EloRule { Name = "Auditoría", KFactor = 32 };
            seed.EloRules.Add(rule);
            seed.SaveChanges();
            previousId = previous.Id;
            nextId = next.Id;
            var tournament = new Tournament
            {
                Code = "AUDIT113",
                Name = "Torneo auditado",
                Description = "Torneo para verificar rollback de obligatorias",
                Capacity = 8,
                OrganizerId = organizer.Id,
                EloRuleId = rule.Id,
                RequiredSkillIds = [previousId],
            };
            var start = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
            tournament.SetDates(start, start.AddDays(2));
            seed.Tournaments.Add(tournament);
            seed.SaveChanges();
            tournamentId = tournament.Id;
        }

        using var context = NewContext();
        if (rejectAudit)
        {
            context.Database.ExecuteSqlRaw("CREATE TRIGGER RejectMandatoryAudit BEFORE INSERT ON AuditLogs BEGIN SELECT RAISE(ABORT, 'Audit rejected'); END;");
        }

        var runner = new TransactionRunner(context, NullLogger<TransactionRunner>.Instance);
        var service = new TournamentService(new TournamentRepository(context), new UserRepository(context),
            new SkillRepository(context), new PlayerSkillRepository(context), new EloRuleRepository(context),
            runner, new AuditLogger(new AuditLogRepository(context), clock.Object, runner));

        if (rejectAudit)
        {
            var error = Assert.ThrowsExactly<DbUpdateException>(() =>
                service.SetMandatorySkills(tournamentId, [nextId], organizer));
            StringAssert.Contains(error.InnerException!.Message, "Audit rejected");
            Assert.IsEmpty(context.ChangeTracker.Entries());
        }
        else
        {
            service.SetMandatorySkills(tournamentId, [nextId], organizer);
        }

        Assert.IsFalse(runner.IsActive);
        using var read = NewContext();
        CollectionAssert.AreEqual(new List<int> { rejectAudit ? previousId : nextId },
            read.Tournaments.Single().RequiredSkillIds);
        Assert.AreEqual(rejectAudit ? 0 : 1, read.AuditLogs.Count());
        if (!rejectAudit)
        {
            var log = read.AuditLogs.Single();
            Assert.AreEqual(organizer.Id, log.ResponsibleUserId);
            Assert.AreEqual(organizer.Nickname, log.ResponsibleUser);
            Assert.AreEqual("Se modificaron las skills obligatorias: AUDIT01 → NEXT113.", log.Description);
        }
    }

    private static User Actor(int id = 7, string nickname = "OriginalNickname") =>
        new("Audit", "Actor", "actor@farmeort.local", nickname, "hash", new DateTime(1990, 1, 1), Role.Administrator) { Id = id };

    private static Skill Skill() => new()
    {
        Code = "AUDIT01",
        Name = "Aura farming",
        Description = "Posar con confianza hasta que el aura sube.",
        Category = SkillCategory.Gestual,
        Difficulty = 3,
    };
}