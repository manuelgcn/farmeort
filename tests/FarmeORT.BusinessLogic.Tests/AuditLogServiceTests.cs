using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class AuditLogServiceTests
{
    private readonly Mock<IAuditLogRepository> repository = new(MockBehavior.Strict);
    private readonly Mock<TimeProvider> clock = new();
    private readonly AuditLogService service;

    public AuditLogServiceTests()
    {
        clock.Setup(provider => provider.LocalTimeZone).Returns(CreateTimeZone());
        service = new AuditLogService(repository.Object, clock.Object);
    }

    [TestMethod]
    public void FindConvertsBothLocalLimitsToUtcAndReturnsTheHistoricalLog()
    {
        var from = new DateTime(2026, 10, 31, 23, 0, 0);
        var to = new DateTime(2026, 11, 1, 3, 0, 0);
        var fromUtc = new DateTime(2026, 11, 1, 1, 0, 0, DateTimeKind.Utc);
        var toUtc = new DateTime(2026, 11, 1, 6, 0, 0, DateTimeKind.Utc);
        var historicalLog = new AuditLog(fromUtc, AuditEntityType.Tournament, 42, "Se creó el torneo.", 7, "OriginalName");
        repository.Setup(repo => repo.Find(
                AuditEntityType.Tournament,
                42,
                It.Is<DateTime>(value => value == fromUtc && value.Kind == DateTimeKind.Utc),
                It.Is<DateTime>(value => value == toUtc && value.Kind == DateTimeKind.Utc)))
            .Returns([historicalLog]);

        var logs = service.Find(AuditEntityType.Tournament, 42, from, to);

        Assert.HasCount(1, logs);
        Assert.AreSame(historicalLog, logs[0]);
    }

    [TestMethod]
    public void FindRejectsAnUndefinedEntityType()
    {
        var from = new DateTime(2026, 10, 23, 8, 0, 0);

        Assert.ThrowsExactly<ValidationException>(
            () => service.Find((AuditEntityType)int.MaxValue, 42, from, from.AddHours(1)),
            "An undefined entity type must be rejected.");
    }

    [TestMethod]
    public void FindRejectsNonPositiveEntityIds()
    {
        var from = new DateTime(2026, 10, 23, 8, 0, 0);
        var to = from.AddHours(1);

        Assert.ThrowsExactly<ValidationException>(
            () => service.Find(AuditEntityType.Skill, 0, from, to), "A zero entity ID must be rejected.");
        Assert.ThrowsExactly<ValidationException>(
            () => service.Find(AuditEntityType.Skill, -1, from, to), "A negative entity ID must be rejected.");
    }

    [TestMethod]
    public void FindRejectsEqualOrReversedLimits()
    {
        var from = new DateTime(2026, 10, 23, 8, 0, 0);

        var error = Assert.ThrowsExactly<ValidationException>(
            () => service.Find(AuditEntityType.Skill, 42, from, from), "Equal limits must be rejected.");
        Assert.AreEqual("La fecha 'from' debe ser anterior a la fecha 'to'.", error.Message);
        Assert.ThrowsExactly<ValidationException>(
            () => service.Find(AuditEntityType.Skill, 42, from, from.AddHours(-1)), "Reversed limits must be rejected.");
    }

    [TestMethod]
    public void FindRejectsANonexistentLocalLimit()
    {
        var from = new DateTime(2026, 3, 8, 1, 0, 0);
        var to = new DateTime(2026, 3, 8, 2, 30, 0);

        var error = Assert.ThrowsExactly<ValidationException>(
            () => service.Find(AuditEntityType.Skill, 42, from, to), "A nonexistent local time must be a validation error.");
        StringAssert.Contains(error.Message, "'to'");
    }

    [TestMethod]
    public void FindRejectsAnAmbiguousLocalLimit()
    {
        var from = new DateTime(2026, 11, 1, 1, 30, 0);
        var to = new DateTime(2026, 11, 1, 3, 0, 0);

        var error = Assert.ThrowsExactly<ValidationException>(
            () => service.Find(AuditEntityType.Skill, 42, from, to), "An ambiguous local time must be rejected.");
        StringAssert.Contains(error.Message, "'from'");
    }

    [TestMethod]
    public void FindRequiresWallClockLimitsWithoutAKind()
    {
        var from = new DateTime(2026, 10, 23, 8, 0, 0);
        var to = from.AddHours(1);

        var utcError = Assert.ThrowsExactly<ValidationException>(
            () => service.Find(AuditEntityType.Skill, 42, DateTime.SpecifyKind(from, DateTimeKind.Utc), to),
            "A UTC limit must not be interpreted as a local time.");
        StringAssert.Contains(utcError.Message, "'from'");
        var localError = Assert.ThrowsExactly<ValidationException>(
            () => service.Find(AuditEntityType.Skill, 42, from, DateTime.SpecifyKind(to, DateTimeKind.Local)));
        StringAssert.Contains(localError.Message, "'to'");
    }

    [TestMethod]
    public void FindRejectsLocalLimitsOutsideTheRepresentableUtcRange()
    {
        var to = new DateTime(9999, 12, 31, 23, 0, 0);
        var upperError = Assert.ThrowsExactly<ValidationException>(
            () => service.Find(AuditEntityType.Skill, 42, to.AddDays(-1), to),
            "An overflowing upper UTC limit must be rejected.");
        StringAssert.Contains(upperError.Message, "'to'");

        clock.Setup(provider => provider.LocalTimeZone).Returns(
            TimeZoneInfo.CreateCustomTimeZone("East", TimeSpan.FromHours(3), "East", "East"));
        var from = DateTime.MinValue;
        var lowerError = Assert.ThrowsExactly<ValidationException>(
            () => service.Find(AuditEntityType.Skill, 42, from, from.AddDays(1)));
        StringAssert.Contains(lowerError.Message, "'from'");
    }

    private static TimeZoneInfo CreateTimeZone()
    {
        var transitionTime = new DateTime(1, 1, 1, 2, 0, 0);
        var daylightSavingRule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            new DateTime(2026, 1, 1),
            new DateTime(2026, 12, 31),
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(transitionTime, 3, 8),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(transitionTime, 11, 1));
        return TimeZoneInfo.CreateCustomTimeZone(
            "AuditTest", TimeSpan.FromHours(-3), "Audit test", "Standard", "Daylight", [daylightSavingRule]);
    }
}
