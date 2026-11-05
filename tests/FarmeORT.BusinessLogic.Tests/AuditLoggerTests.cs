using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class AuditLoggerTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 4, 8, 30, 0, TimeSpan.FromHours(-3));

    [TestMethod]
    public void NullResponsibleUserIsRejectedBeforePersistence()
    {
        var repository = new Mock<IAuditLogRepository>(MockBehavior.Strict);
        var transactions = new Mock<ITransactionRunner>();
        transactions.SetupGet(t => t.IsActive).Returns(true);
        var logger = new AuditLogger(repository.Object, TimeProvider.System, transactions.Object);

        Assert.ThrowsExactly<ValidationException>(() =>
            logger.Record(AuditEntityType.Skill, 42, "Se creó la skill.", null!));

        repository.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void HumanEventUsesTheUtcClockAndHistoricalActor()
    {
        var repository = new Mock<IAuditLogRepository>(MockBehavior.Strict);
        repository.Setup(r => r.Add(It.IsAny<AuditLog>())).Returns((AuditLog log) => log);
        var clock = new Mock<TimeProvider>();
        clock.Setup(c => c.GetUtcNow()).Returns(Now);
        var transactions = new Mock<ITransactionRunner>();
        transactions.SetupGet(t => t.IsActive).Returns(true);
        IAuditLogger logger = new AuditLogger(repository.Object, clock.Object, transactions.Object);

        var saved = logger.Record(AuditEntityType.Skill, 42, " Se creó la skill. ", Actor());

        Assert.AreEqual(Now.UtcDateTime, saved.OccurredAt);
        Assert.AreEqual(DateTimeKind.Utc, saved.OccurredAt.Kind);
        Assert.AreEqual(AuditEntityType.Skill, saved.EntityType);
        Assert.AreEqual(42, saved.EntityId);
        Assert.AreEqual("Se creó la skill.", saved.Description);
        Assert.AreEqual(7, saved.ResponsibleUserId);
        Assert.AreEqual("OriginalNickname", saved.ResponsibleUser);
        repository.Verify(r => r.Add(saved), Times.Once);
        clock.Verify(c => c.GetUtcNow(), Times.Once);
    }

    [TestMethod]
    public void TournamentEventUsesTheUtcClockAndHistoricalActor()
    {
        var repository = new Mock<IAuditLogRepository>(MockBehavior.Strict);
        repository.Setup(r => r.Add(It.IsAny<AuditLog>())).Returns((AuditLog log) => log);
        var clock = new Mock<TimeProvider>();
        clock.Setup(c => c.GetUtcNow()).Returns(Now);
        var transactions = new Mock<ITransactionRunner>();
        transactions.SetupGet(t => t.IsActive).Returns(true);
        var logger = new AuditLogger(repository.Object, clock.Object, transactions.Object);

        var saved = logger.Record(AuditEntityType.Tournament, 42, "Se actualizó el torneo.", Actor());

        Assert.AreEqual(Now.UtcDateTime, saved.OccurredAt);
        Assert.AreEqual(DateTimeKind.Utc, saved.OccurredAt.Kind);
        Assert.AreEqual(AuditEntityType.Tournament, saved.EntityType);
        Assert.AreEqual(42, saved.EntityId);
        Assert.AreEqual("Se actualizó el torneo.", saved.Description);
        Assert.AreEqual(7, saved.ResponsibleUserId);
        Assert.AreEqual("OriginalNickname", saved.ResponsibleUser);
        repository.Verify(r => r.Add(saved), Times.Once);
        clock.Verify(c => c.GetUtcNow(), Times.Once);
    }

    [TestMethod]
    public void EventOutsideATransactionDoesNotReachTheRepository()
    {
        var repository = new Mock<IAuditLogRepository>(MockBehavior.Strict);
        var clock = new Mock<TimeProvider>();
        clock.Setup(c => c.GetUtcNow()).Returns(Now);
        var logger = new AuditLogger(repository.Object, clock.Object, Mock.Of<ITransactionRunner>());

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            logger.Record(AuditEntityType.Skill, 42, "Se creó la skill.", Actor(nickname: "Administrator")));

        repository.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void InvalidActorIsRejectedByTheDomainBeforePersistence(int actorId)
    {
        var repository = new Mock<IAuditLogRepository>(MockBehavior.Strict);
        var clock = new Mock<TimeProvider>();
        clock.Setup(c => c.GetUtcNow()).Returns(Now);
        var transactions = new Mock<ITransactionRunner>();
        transactions.SetupGet(t => t.IsActive).Returns(true);
        var logger = new AuditLogger(repository.Object, clock.Object, transactions.Object);

        Assert.ThrowsExactly<ValidationException>(() =>
            logger.Record(AuditEntityType.Skill, 42, "Se creó la skill.", Actor(id: actorId, nickname: "Administrator")));

        repository.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void RepositoryFailurePropagatesWithoutReportingSuccess()
    {
        var failure = new InvalidOperationException("Falló el guardado de auditoría.");
        var repository = new Mock<IAuditLogRepository>();
        repository.Setup(r => r.Add(It.IsAny<AuditLog>())).Throws(failure);
        var clock = new Mock<TimeProvider>();
        clock.Setup(c => c.GetUtcNow()).Returns(Now);
        var transactions = new Mock<ITransactionRunner>();
        transactions.SetupGet(t => t.IsActive).Returns(true);
        var logger = new AuditLogger(repository.Object, clock.Object, transactions.Object);

        var observed = Assert.ThrowsExactly<InvalidOperationException>(() =>
            logger.Record(AuditEntityType.Skill, 42, "Se creó la skill.", Actor(nickname: "Administrator")));

        Assert.AreSame(failure, observed);
    }

    [TestMethod]
    public void ChangingTheUserAfterLoggingKeepsItsHistoricalIdentity()
    {
        var repository = new Mock<IAuditLogRepository>(MockBehavior.Strict);
        repository.Setup(r => r.Add(It.IsAny<AuditLog>())).Returns((AuditLog log) => log);
        var transactions = new Mock<ITransactionRunner>();
        transactions.SetupGet(t => t.IsActive).Returns(true);
        var logger = new AuditLogger(repository.Object, TimeProvider.System, transactions.Object);
        var actor = Actor();

        var saved = logger.Record(AuditEntityType.Skill, 42, "Se creó la skill.", actor);
        actor.Id = 99;
        actor.Nickname = "RenamedNickname";

        Assert.AreEqual(7, saved.ResponsibleUserId);
        Assert.AreEqual("OriginalNickname", saved.ResponsibleUser);
        repository.Verify(r => r.Add(saved), Times.Once);
    }

    private static User Actor(int id = 7, string nickname = "OriginalNickname") =>
        new("Audit", "Actor", "actor@farmeort.local", nickname, "hash", new DateTime(1990, 1, 1), Role.Administrator) { Id = id };
}