using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Sessions;
using FarmeORT.WebApi.Controllers;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class SessionsControllerTests
{
    [TestMethod]
    public void Login_PassesCredentialsAndReturnsTokenAndUserWith200()
    {
        var user = new User("Juan", "Perez", "Juan@example.com", "Juan123", "ValidPassword#123",
            new DateTime(2000, 1, 1), Role.Player)
        { Id = 7 };
        var session = new Session("opaque-token", user);
        var service = new Mock<ISessionService>(MockBehavior.Strict);
        service.Setup(s => s.Login("Juan@example.com", "ValidPassword#123")).Returns(session);
        var controller = new SessionsController(service.Object);

        var result = controller.Login(new LoginRequest("Juan@example.com", "ValidPassword#123"));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        var ok = (OkObjectResult)result;
        Assert.AreEqual(StatusCodes.Status200OK, ok.StatusCode);
        Assert.IsInstanceOfType<SessionResponse>(ok.Value);
        Assert.AreEqual(new SessionResponse("opaque-token", new SessionUserResponse(7, "Juan123", Role.Player)), ok.Value);
        service.Verify(s => s.Login("Juan@example.com", "ValidPassword#123"), Times.Once);
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Logout_PassesRawHeaderAndReturns204()
    {
        var service = new Mock<ISessionService>(MockBehavior.Strict);
        service.Setup(s => s.Logout("raw-token"));
        var controller = new SessionsController(service.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
        controller.Request.Headers.Authorization = "raw-token";

        var result = controller.Logout();

        Assert.IsInstanceOfType<NoContentResult>(result);
        Assert.AreEqual(StatusCodes.Status204NoContent, ((NoContentResult)result).StatusCode);
        service.Verify(s => s.Logout("raw-token"), Times.Once);
        service.VerifyNoOtherCalls();
    }
}