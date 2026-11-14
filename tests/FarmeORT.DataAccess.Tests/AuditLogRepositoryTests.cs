using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class AuditLogRepositoryTests
{
    private static readonly DateTime OccurredAt = new(2026, 11, 3, 14, 30, 0, DateTimeKind.Utc);

    [TestMethod]
    public void AuditLogsHaveAPhysicalNonUniqueIndexByEntityTypeEntityIdAndOccurredAt()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();

        var matchingIndexes = context.Database.SqlQueryRaw<int>("""
            SELECT COUNT(*) AS Value
            FROM pragma_index_list('AuditLogs') AS indexes
            WHERE indexes.[unique] = 0
              AND (SELECT group_concat(name, ',')
                   FROM (SELECT name FROM pragma_index_info(indexes.name) ORDER BY seqno))
                  = 'EntityType,EntityId,OccurredAt'
            """).Single();

        Assert.AreEqual(1, matchingIndexes,
            "AuditLogs requires a physical non-unique index with EntityType, EntityId, OccurredAt in that order.");
    }

    [TestMethod]
    public void FindReturnsOnlyTheRequestedEntityAndItsHistoricalValues()
    {
        using var database = new RepositoryDatabase();
        int expectedId;
        using (var write = database.NewContext())
        {
            var writer = new AuditLogRepository(write);
            expectedId = writer.Add(new AuditLog(OccurredAt, AuditEntityType.Skill, 42, "Se editó la skill.", 7, "OriginalName")).Id;
            writer.Add(new AuditLog(OccurredAt, AuditEntityType.Skill, 43, "Otra skill.", 7, "Administrator"));
            writer.Add(new AuditLog(OccurredAt, AuditEntityType.Tournament, 42, "Un torneo.", 8, "Organizer"));
        }

        using var read = database.NewContext();
        IAuditLogRepository repository = new AuditLogRepository(read);
        var logs = repository.Find(AuditEntityType.Skill, 42, OccurredAt.AddHours(-1), OccurredAt.AddHours(1));

        Assert.HasCount(1, logs, "The entity filter must return its one matching log.");
        var log = logs[0];
        Assert.AreEqual(expectedId, log.Id);
        Assert.AreEqual(DateTimeKind.Utc, log.OccurredAt.Kind);
        Assert.AreEqual("Se editó la skill.", log.Description);
        Assert.AreEqual(7, log.ResponsibleUserId);
        Assert.AreEqual("OriginalName", log.ResponsibleUser);
    }

    [TestMethod]
    public void FindIncludesTheLowerLimitAndExcludesTheUpperLimit()
    {
        using var database = new RepositoryDatabase();
        var from = OccurredAt;
        var to = from.AddHours(1);
        int lowerId;
        int beforeUpperId;
        using (var write = database.NewContext())
        {
            var writer = new AuditLogRepository(write);
            writer.Add(new AuditLog(from.AddTicks(-1), AuditEntityType.Tournament, 42, "Antes del rango.", 7, "Administrator"));
            lowerId = writer.Add(new AuditLog(from, AuditEntityType.Tournament, 42, "Límite inferior.", 7, "Administrator")).Id;
            beforeUpperId = writer.Add(new AuditLog(to.AddTicks(-1), AuditEntityType.Tournament, 42, "Dentro del rango.", 7, "Administrator")).Id;
            writer.Add(new AuditLog(to, AuditEntityType.Tournament, 42, "Límite superior.", 7, "Administrator"));
            writer.Add(new AuditLog(to.AddTicks(1), AuditEntityType.Tournament, 42, "Después del rango.", 7, "Administrator"));
        }

        using var read = database.NewContext();
        var repository = new AuditLogRepository(read);
        var logs = repository.Find(AuditEntityType.Tournament, 42, from, to);

        CollectionAssert.AreEquivalent(
            new[] { lowerId, beforeUpperId }, logs.Select(log => log.Id).ToArray(), "Only logs inside the half-open interval are included.");
        Assert.IsEmpty(repository.Find(AuditEntityType.Tournament, 42, to.AddHours(1), to.AddHours(2)));
    }

    [TestMethod]
    public void FindOrdersByNewestInstantThenByAscendingId()
    {
        using var database = new RepositoryDatabase();
        int olderId;
        int firstTiedId;
        int secondTiedId;
        using (var write = database.NewContext())
        {
            var writer = new AuditLogRepository(write);
            olderId = writer.Add(new AuditLog(OccurredAt.AddMinutes(-1), AuditEntityType.Skill, 42, "Evento anterior.", 7, "Administrator")).Id;
            firstTiedId = writer.Add(new AuditLog(OccurredAt, AuditEntityType.Skill, 42, "Primer evento del mismo instante.", 7, "Administrator")).Id;
            secondTiedId = writer.Add(new AuditLog(OccurredAt, AuditEntityType.Skill, 42, "Segundo evento del mismo instante.", 7, "Administrator")).Id;
        }

        using var read = database.NewContext();
        var repository = new AuditLogRepository(read);
        var logs = repository.Find(AuditEntityType.Skill, 42, OccurredAt.AddHours(-1), OccurredAt.AddHours(1));

        CollectionAssert.AreEqual(
            new[] { firstTiedId, secondTiedId, olderId }, logs.Select(log => log.Id).ToArray(), "Logs must be sorted by instant and then ID.");
    }

    [TestMethod]
    public void DatabaseRejectsNullResponsibleUserId()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();

        var error = Assert.ThrowsExactly<SqliteException>(() => context.Database.ExecuteSqlInterpolated($"""
            INSERT INTO AuditLogs (OccurredAt, EntityType, EntityId, Description, ResponsibleUserId, ResponsibleUser)
            VALUES ({OccurredAt}, {"Skill"}, {42}, {"Se creó la skill."}, NULL, {"Administrator"})
            """));

        Assert.AreEqual(1299, error.SqliteExtendedErrorCode);
        StringAssert.Contains(error.Message, "AuditLogs.ResponsibleUserId");
    }

    [TestMethod]
    public void AddedLogsReceiveDistinctIdsAndCanBeReadFromAnotherContext()
    {
        using var database = new RepositoryDatabase();
        var first = new AuditLog(OccurredAt, AuditEntityType.Skill, 42, "Se creó la skill.", 7, "Administrator");
        var second = new AuditLog(OccurredAt, AuditEntityType.Tournament, 42, "Se creó el torneo.", 8, "Organizer");
        Assert.AreEqual(0, first.Id);
        Assert.AreEqual(0, second.Id);

        using (var write = database.NewContext())
        {
            IAuditLogRepository repository = new AuditLogRepository(write);
            Assert.AreSame(first, repository.Add(first));
            Assert.AreSame(second, repository.Add(second));
        }

        Assert.IsGreaterThan(0, first.Id);
        Assert.IsGreaterThan(0, second.Id);
        Assert.AreNotEqual(first.Id, second.Id);

        using var read = database.NewContext();
        var reader = new AuditLogRepository(read);
        var saved = reader.GetById(first.Id);
        Assert.IsNotNull(saved);
        Assert.AreEqual(first.Id, saved.Id);
        Assert.AreEqual(OccurredAt, saved.OccurredAt);
        Assert.AreEqual(AuditEntityType.Skill, saved.EntityType);
        Assert.AreEqual(42, saved.EntityId);
        Assert.AreEqual("Se creó la skill.", saved.Description);
        Assert.AreEqual(7, saved.ResponsibleUserId);
        Assert.AreEqual("Administrator", saved.ResponsibleUser);
        Assert.AreEqual<AuditEntityType?>(AuditEntityType.Tournament, reader.GetById(second.Id)?.EntityType);
        Assert.IsNull(reader.GetById(int.MaxValue));
    }

    [TestMethod]
    public void RenamingAUserPreservesTheResponsibleUserIdAndOriginalNickname()
    {
        using var database = new RepositoryDatabase();
        var actor = RepositoryDatabase.Player("OriginalName");
        int logId;
        using (var write = database.NewContext())
        {
            new UserRepository(write).Add(actor);
            var log = new AuditLog(OccurredAt, AuditEntityType.Skill, 42, "Se creó la skill.", actor.Id, actor.Nickname);
            logId = new AuditLogRepository(write).Add(log).Id;
        }

        using (var rename = database.NewContext())
        {
            var user = rename.Users.Single(user => user.Id == actor.Id);
            user.Nickname = "RenamedPlayer";
            rename.SaveChanges();
        }

        using var read = database.NewContext();
        var saved = new AuditLogRepository(read).GetById(logId);
        Assert.IsNotNull(saved);
        Assert.AreEqual(actor.Id, saved.ResponsibleUserId);
        Assert.AreEqual("OriginalName", saved.ResponsibleUser);
        Assert.AreEqual("RenamedPlayer", read.Users.Single(user => user.Id == actor.Id).Nickname);
    }

    [TestMethod]
    [DataRow(AuditEntityType.Skill, "Skill")]
    [DataRow(AuditEntityType.Tournament, "Tournament")]
    public void HumanLogRoundTripsAndStoresTheEntityTypeAsText(AuditEntityType entityType, string storedName)
    {
        using var database = new RepositoryDatabase();
        var log = new AuditLog(OccurredAt, entityType, 42, "Se actualizó el registro.", 7, "Administrator");
        using (var write = database.NewContext())
        {
            new AuditLogRepository(write).Add(log);
        }

        using var read = database.NewContext();
        var saved = new AuditLogRepository(read).GetById(log.Id);
        Assert.IsNotNull(saved);
        Assert.AreEqual(entityType, saved.EntityType);
        Assert.AreEqual(7, saved.ResponsibleUserId);
        Assert.AreEqual("Administrator", saved.ResponsibleUser);
        var storedType = read.Database.SqlQuery<string>(
            $"SELECT EntityType AS Value FROM AuditLogs WHERE Id = {log.Id}").Single();
        Assert.AreEqual(storedName, storedType);
    }

    [TestMethod]
    public void ReloadedTimestampPreservesUtcKindAndTicks()
    {
        using var database = new RepositoryDatabase();
        var occurredAt = OccurredAt.AddTicks(1_234_567);
        var log = new AuditLog(occurredAt, AuditEntityType.Skill, 42, "Se creó la skill.", 7, "Administrator");
        using (var write = database.NewContext())
        {
            new AuditLogRepository(write).Add(log);
        }

        using var read = database.NewContext();
        var saved = new AuditLogRepository(read).GetById(log.Id);
        Assert.IsNotNull(saved);
        Assert.AreEqual(DateTimeKind.Utc, saved.OccurredAt.Kind);
        Assert.AreEqual(occurredAt.Ticks, saved.OccurredAt.Ticks);
    }

    [TestMethod]
    [DataRow(nameof(AuditLog.OccurredAt))]
    [DataRow(nameof(AuditLog.EntityType))]
    [DataRow(nameof(AuditLog.EntityId))]
    [DataRow(nameof(AuditLog.Description))]
    [DataRow(nameof(AuditLog.ResponsibleUser))]
    public void DatabaseRejectsNullForRequiredField(string field)
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        DateTime? occurredAt = field == nameof(AuditLog.OccurredAt) ? null : OccurredAt;
        var entityType = field == nameof(AuditLog.EntityType) ? null : "Skill";
        int? entityId = field == nameof(AuditLog.EntityId) ? null : 42;
        var description = field == nameof(AuditLog.Description) ? null : "Se creó la skill.";
        var responsibleUser = field == nameof(AuditLog.ResponsibleUser) ? null : "Administrator";

        var error = Assert.ThrowsExactly<SqliteException>(() => context.Database.ExecuteSqlInterpolated($"""
            INSERT INTO AuditLogs (OccurredAt, EntityType, EntityId, Description, ResponsibleUserId, ResponsibleUser)
            VALUES ({occurredAt}, {entityType}, {entityId}, {description}, {7}, {responsibleUser})
            """));

        const int notNullConstraint = 1299;
        Assert.AreEqual(notNullConstraint, error.SqliteExtendedErrorCode);
        StringAssert.Contains(error.Message, $"AuditLogs.{field}");
    }
}
