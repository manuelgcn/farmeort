using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Registrations;
using FarmeORT.WebApi.Controllers;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class RegistrationsControllerTests
{
    private readonly Mock<IRegistrationService> service = new();
    private readonly RegistrationsController controller;
    private readonly User player =
        new("Pedro", "Perez", "pepe@farmeort.uy", "pepe", "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player)
        {
            Id = 10,
        };

    public RegistrationsControllerTests()
    {
        controller = new RegistrationsController(service.Object);
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = player;
    }

    [TestMethod]
    public void PostReturnsCreatedRegistrationOfTheCurrentPlayer()
    {
        service.Setup(s => s.Register(1, player)).Returns(new Registration(player) { Id = 7 });

        var result = controller.Register(1);

        Assert.IsInstanceOfType<ObjectResult>(result);
        var createdResult = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
        Assert.AreEqual(new RegistrationResponse(7, 10, "pepe", RegistrationStatus.Accepted), createdResult.Value);
    }

    [TestMethod]
    public void PatchReturnsRegistrationWithItsNewStatus()
    {
        var cancelledRegistration = new Registration(player) { Id = 7 };
        cancelledRegistration.Cancel();
        service.Setup(s => s.SetStatus(1, 7, RegistrationStatus.Cancelled, player)).Returns(cancelledRegistration);

        var result = controller.SetStatus(1, 7, new SetRegistrationStatusRequest(RegistrationStatus.Cancelled));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual(
            new RegistrationResponse(7, 10, "pepe", RegistrationStatus.Cancelled),
            ((OkObjectResult)result).Value);
    }

    [TestMethod]
    public void PatchWithoutStatusThrows()
    {
        Assert.ThrowsExactly<ValidationException>(
            () => controller.SetStatus(1, 7, new SetRegistrationStatusRequest(null)));
        service.Verify(
            s => s.SetStatus(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<RegistrationStatus>(), It.IsAny<User>()),
            Times.Never);
    }
}
