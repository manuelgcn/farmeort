using System.Globalization;

using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.AuditLogs;
using FarmeORT.WebApi.Controllers;

using Microsoft.AspNetCore.Mvc;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class AuditLogsControllerTests
{
    [TestMethod]
    [DataRow("2026-10-23T08:00", 0)]
    [DataRow("2026-10-23T08:00:00", 0)]
    [DataRow("2026-10-23T08:00:00.1", 1_000_000)]
    [DataRow("2026-10-23T08:00:00.1234567", 1_234_567)]
    public void GetPassesUnspecifiedLimitsRegardlessOfCurrentCulture(string from, int fractionTicks)
    {
        var service = new Mock<IAuditLogService>(MockBehavior.Strict);
        var expectedFrom = new DateTime(2026, 10, 23, 8, 0, 0).AddTicks(fractionTicks);
        var expectedTo = new DateTime(2026, 10, 23, 9, 0, 0);
        service.Setup(logs => logs.Find(
                AuditEntityType.Skill,
                42,
                It.Is<DateTime>(date => date == expectedFrom && date.Kind == DateTimeKind.Unspecified),
                It.Is<DateTime>(date => date == expectedTo && date.Kind == DateTimeKind.Unspecified)))
            .Returns([]);
        var clock = new Mock<TimeProvider>();
        clock.Setup(provider => provider.LocalTimeZone).Returns(TimeZoneInfo.Utc);
        var controller = new AuditLogsController(service.Object, clock.Object);
        var query = new AuditLogQuery { EntityName = "Skill", EntityId = 42, From = from, To = "2026-10-23T09:00" };
        var originalCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("th-TH");
            var result = controller.Get(query);

            Assert.IsInstanceOfType<OkObjectResult>(result);
            var body = ((OkObjectResult)result).Value;
            Assert.IsInstanceOfType<IEnumerable<AuditLogResponse>>(body);
            Assert.IsEmpty((IEnumerable<AuditLogResponse>)body!);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }

        service.VerifyAll();
        service.VerifyNoOtherCalls();
    }
}