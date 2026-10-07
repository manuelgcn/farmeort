using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Users;
using FarmeORT.WebApi.Controllers;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class UsersControllerTests
{
    [TestMethod]
    public void Create_DelegatesValidatedEntityAndMapsStoredResponse()
    {
        var user = User();
        var service = new Mock<IUserService>(MockBehavior.Strict);
        service.Setup(s => s.Create(It.Is<UserCreation>(u =>
            u.Name == user.Name && u.LastName == user.LastName && u.Email == user.Email &&
            u.Nickname == user.Nickname && u.Password == TestCredentials.Password && u.BirthDate == user.BirthDate &&
            u.Role == user.Role))).Returns(user);
        var controller = new UsersController(service.Object);

        var result = (CreatedAtActionResult)controller.Create(new CreateUserRequest(
            user.Name, user.LastName, user.Email, user.Nickname, TestCredentials.Password, user.BirthDate, user.Role));

        Assert.AreEqual(201, result.StatusCode);
        Assert.AreEqual(nameof(UsersController.GetById), result.ActionName);
        Assert.AreEqual(user.Id, result.RouteValues!["id"]);
        Assert.AreEqual(UserResponse.FromEntity(user), result.Value);
        service.VerifyAll();
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void GetById_DelegatesAndMapsResponse()
    {
        var user = User();
        var service = new Mock<IUserService>(MockBehavior.Strict);
        service.Setup(s => s.GetById(7)).Returns(user);
        var result = (OkObjectResult)new UsersController(service.Object).GetById(7);
        Assert.AreEqual(UserResponse.FromEntity(user), result.Value);
        service.Verify(s => s.GetById(7), Times.Once);
    }

    [TestMethod]
    public void GetAll_MapsAllQueryParametersAndResponses()
    {
        var user = User();
        var service = new Mock<IUserService>(MockBehavior.Strict);
        service.Setup(s => s.GetAll(new UserFilter("ju", "per", "123"))).Returns([user]);
        var result = (OkObjectResult)new UsersController(service.Object).GetAll("ju", "per", "123");
        CollectionAssert.AreEqual(new[] { UserResponse.FromEntity(user) }, ((IEnumerable<UserResponse>)result.Value!).ToArray());
        service.VerifyAll();
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Update_PassesExactAuthenticatedUserFromContextAndMapsChanges()
    {
        var admin = User();
        admin.Role = Role.Administrator;
        var updated = User();
        var service = new Mock<IUserService>(MockBehavior.Strict);
        var request = new UpdateUserRequest("Maria", "Lopez", "maria@example.com", "Maria123", null,
            new DateTime(1990, 2, 3), Role.Organizer);
        service.Setup(s => s.Update(It.Is<User>(u => ReferenceEquals(u, admin)), 42,
            new UserUpdate("Maria", "Lopez", "maria@example.com", "Maria123", null, new DateTime(1990, 2, 3), Role.Organizer)))
            .Returns(updated);
        var controller = new UsersController(service.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = admin;

        var result = (OkObjectResult)controller.Update(42, request);

        Assert.AreEqual(200, result.StatusCode);
        Assert.AreEqual(UserResponse.FromEntity(updated), result.Value);
        service.VerifyAll();
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Delete_PassesExactAuthenticatedUserAndReturnsNoContent()
    {
        var admin = User();
        admin.Role = Role.Administrator;
        var service = new Mock<IUserService>(MockBehavior.Strict);
        service.Setup(s => s.Delete(It.Is<User>(u => ReferenceEquals(u, admin)), 42));
        var controller = new UsersController(service.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };
        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = admin;

        var result = (NoContentResult)controller.Delete(42);

        Assert.AreEqual(204, result.StatusCode);
        service.Verify(s => s.Delete(It.Is<User>(u => ReferenceEquals(u, admin)), 42), Times.Once);
        service.VerifyNoOtherCalls();
    }

    private static User User() => new("Juan", "Perez", "juan@example.com", "Juan123", TestCredentials.PasswordHash,
        new DateTime(2000, 1, 1), Role.Player)
    { Id = 7, Elo = 1510 };
}