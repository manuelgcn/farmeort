using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Registrations;
using FarmeORT.WebApi.Controllers;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class RegistrationsQueryControllerTests
{
    private readonly Mock<IRegistrationService> service = new();
    private readonly RegistrationsQueryController controller;
    private readonly User player =
        new("Pedro", "Perez", "pepe@farmeort.uy", "pepe", "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player)
        {
            Id = 10,
        };

    public RegistrationsQueryControllerTests()
    {
        controller = new RegistrationsQueryController(service.Object);
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = player;
    }

    [TestMethod]
    public void GetAllReturnsEntriesMappedToResponses()
    {
        var tournament = new Tournament { Id = 3, Code = "AURA2026" };
        var registration = new Registration(player) { Id = 7 };
        registration.RegisteredAt = new DateTime(2026, 10, 1, 18, 30, 0, DateTimeKind.Utc);
        service.Setup(s => s.GetAll(It.IsAny<RegistrationFilter>(), player))
            .Returns([new RegistrationEntry(tournament, registration)]);

        var result = controller.GetAll(null, null, null, null);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        var response = ((OkObjectResult)result).Value as IEnumerable<RegistrationQueryResponse>;
        Assert.AreEqual(
            new RegistrationQueryResponse(7, 3, "AURA2026", 10, "pepe", 1200, RegistrationStatus.Accepted, new DateTime(2026, 10, 1, 18, 30, 0, DateTimeKind.Utc)),
            response!.Single());
    }

    [TestMethod]
    public void GetAllPassesTheQueryFiltersToTheService()
    {
        service.Setup(s => s.GetAll(It.IsAny<RegistrationFilter>(), player)).Returns([]);

        controller.GetAll(tournamentId: 3, status: RegistrationStatus.Cancelled, from: new DateOnly(2026, 10, 1), to: new DateOnly(2026, 10, 7));

        service.Verify(s => s.GetAll(
            It.Is<RegistrationFilter>(f => f.TournamentId == 3 && f.Status == RegistrationStatus.Cancelled && f.From == new DateOnly(2026, 10, 1) && f.To == new DateOnly(2026, 10, 7)),
            player), Times.Once);
    }
}