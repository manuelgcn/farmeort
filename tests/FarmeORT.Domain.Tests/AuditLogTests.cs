using FarmeORT.Domain;
using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class AuditLogTests
{
    private static readonly DateTime OccurredAt = new(2026, 11, 3, 14, 30, 0, DateTimeKind.Utc);

    [TestMethod]
    [DataRow(null, "Administrator")]
    [DataRow(" ", "Administrator")]
    [DataRow("Created", null)]
    [DataRow("Created", " ")]
    public void MissingOrBlankTextThrows(string? description, string? responsibleUser)
    {
        Assert.ThrowsExactly<ValidationException>(
            () => new AuditLog(OccurredAt, AuditEntityType.Skill, 42, description!, 7, responsibleUser!));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void NonPositiveResponsibleUserIdThrows(int responsibleUserId)
    {
        Assert.ThrowsExactly<ValidationException>(
            () => new AuditLog(OccurredAt, AuditEntityType.Skill, 42, "Created", responsibleUserId, "Administrator"));
    }

    [TestMethod]
    public void HumanActorKeepsItsIdAndTrimmedSnapshot()
    {
        var log = new AuditLog(OccurredAt, AuditEntityType.Skill, 42, "Created", 7, " Administrator ");

        Assert.AreEqual<int?>(7, log.ResponsibleUserId);
        Assert.AreEqual("Administrator", log.ResponsibleUser);
    }

    [TestMethod]
    public void SystemActorKeepsItsSourceWithoutAUserId()
    {
        var log = AuditLog.ForSystem(OccurredAt, AuditEntityType.Tournament, 42, "Updated", " TournamentMaintenance ");

        Assert.IsNull(log.ResponsibleUserId);
        Assert.AreEqual("TournamentMaintenance", log.ResponsibleUser);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(" ")]
    public void MissingOrBlankSystemSourceThrows(string? systemSource)
    {
        Assert.ThrowsExactly<ValidationException>(
            () => AuditLog.ForSystem(OccurredAt, AuditEntityType.Tournament, 42, "Updated", systemSource!));
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(int.MaxValue)]
    public void UndefinedEntityTypeThrows(int value)
    {
        Assert.ThrowsExactly<ValidationException>(
            () => new AuditLog(OccurredAt, (AuditEntityType)value, 42, "Created", 7, "Administrator"));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void NonPositiveEntityIdThrows(int entityId)
    {
        Assert.ThrowsExactly<ValidationException>(
            () => new AuditLog(OccurredAt, AuditEntityType.Skill, entityId, "Created", 7, "Administrator"));
    }

    [TestMethod]
    [DataRow(DateTimeKind.Local)]
    [DataRow(DateTimeKind.Unspecified)]
    public void NonUtcTimestampThrows(DateTimeKind kind)
    {
        var occurredAt = DateTime.SpecifyKind(OccurredAt, kind);
        Assert.ThrowsExactly<ValidationException>(
            () => new AuditLog(occurredAt, AuditEntityType.Skill, 42, "Created", 7, "Administrator"));
    }
}