using System.Text.Json;

using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models;
using FarmeORT.WebApi.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class PlayersControllerTests
{
    private Mock<IUserService> _userService = null!;
    private RegisterPlayerRequest _request = null!;
    private User _createdUser = null!;
    private PlayersController _controller = null!;

    [TestInitialize]
    public void Initialize()
    {
        _request = new RegisterPlayerRequest
        {
            Name = "Juan",
            LastName = "Ciapessoni",
            Email = "juan@example.com",
            Nickname = "Chopa123",
            Password = "ValidPassword#123",
            BirthDate = DateTime.Today.AddYears(-20),
        };

        _createdUser = new User(
            _request.Name,
            _request.LastName,
            _request.Email,
            _request.Nickname,
            _request.Password,
            _request.BirthDate,
            Role.Player)
        {
            Id = 1,
            Elo = 1200,
        };

        _userService = new Mock<IUserService>(MockBehavior.Strict);
        _userService.Setup(service => service.Register(It.Is<User>(user =>
            user.Name == _request.Name &&
            user.LastName == _request.LastName &&
            user.Email == _request.Email &&
            user.Nickname == _request.Nickname &&
            user.Password == _request.Password &&
            user.BirthDate == _request.BirthDate &&
            user.Role == Role.Player &&
            user.Elo == 1200)))
            .Returns(_createdUser);

        _controller = new PlayersController(_userService.Object);
    }

    [TestMethod]
    public void Register_AllowsAnonymousAccess()
    {
        var controllerType = typeof(PlayersController);
        var registerMethod = controllerType.GetMethod(nameof(PlayersController.Register));
        Assert.IsNotNull(registerMethod);

        var metadata = controllerType.GetCustomAttributes(inherit: true)
            .Concat(registerMethod.GetCustomAttributes(inherit: true));

        Assert.IsTrue(metadata.OfType<IAllowAnonymous>().Any(),
            "Player registration must explicitly allow anonymous visitors.");
    }

    [TestMethod]
    public void Register_WithValidRequest_CallsUserServiceWithRequestData()
    {
        _controller.Register(_request);

        _userService.Verify(service => service.Register(It.Is<User>(user =>
            user.Name == _request.Name &&
            user.LastName == _request.LastName &&
            user.Email == _request.Email &&
            user.Nickname == _request.Nickname &&
            user.Password == _request.Password &&
            user.BirthDate == _request.BirthDate &&
            user.Role == Role.Player &&
            user.Elo == 1200)), Times.Once);
        _userService.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Register_WithValidRequest_Returns201Created()
    {
        var result = _controller.Register(_request);

        Assert.IsInstanceOfType<ObjectResult>(result);
        Assert.AreEqual(StatusCodes.Status201Created, ((ObjectResult)result).StatusCode);
    }

    [TestMethod]
    public void Register_WithValidRequest_ReturnsCreatedPlayerData()
    {
        var result = _controller.Register(_request);

        Assert.IsInstanceOfType<ObjectResult>(result);
        var body = ((ObjectResult)result).Value;
        Assert.IsInstanceOfType<PlayerResponse>(body);
        var response = (PlayerResponse)body;

        Assert.AreEqual(_createdUser.Id, response.Id);
        Assert.AreEqual(_createdUser.Name, response.Name);
        Assert.AreEqual(_createdUser.LastName, response.LastName);
        Assert.AreEqual(_createdUser.Email, response.Email);
        Assert.AreEqual(_createdUser.Nickname, response.Nickname);
        Assert.AreEqual(_createdUser.BirthDate, response.BirthDate);
        Assert.AreEqual(_createdUser.Elo, response.Elo);
    }

    [TestMethod]
    public void Register_ResponseDoesNotExposePassword()
    {
        var result = _controller.Register(_request);

        Assert.IsInstanceOfType<ObjectResult>(result);
        var body = ((ObjectResult)result).Value;
        Assert.IsInstanceOfType<PlayerResponse>(body);

        Assert.IsFalse(body.GetType().GetProperties().Any(property =>
                string.Equals(property.Name, "Password", StringComparison.OrdinalIgnoreCase)),
            "The response contract must not declare a Password property.");

        var json = JsonSerializer.Serialize(body, body.GetType(), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        using var document = JsonDocument.Parse(json);

        Assert.IsFalse(document.RootElement.EnumerateObject().Any(property =>
                string.Equals(property.Name, "Password", StringComparison.OrdinalIgnoreCase)),
            "Password must be absent from the JSON response, even when null or empty.");
    }
}