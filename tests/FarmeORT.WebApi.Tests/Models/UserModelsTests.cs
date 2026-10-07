using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.Models.Users;

namespace FarmeORT.WebApi.Tests.Models;

[TestClass]
public sealed class UserModelsTests
{
    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void CreateRequest_MapsEditableFieldsToCreationInput(Role role)
    {
        var request = Request(role);
        var user = request.ToCreation();
        Assert.AreEqual(request.Name, user.Name);
        Assert.AreEqual(request.LastName, user.LastName);
        Assert.AreEqual(request.Email, user.Email);
        Assert.AreEqual(request.Nickname, user.Nickname);
        Assert.AreEqual(request.Password, user.Password);
        Assert.AreEqual(request.BirthDate, user.BirthDate);
        Assert.AreEqual(role, user.Role);
        Assert.IsNull(user.GetType().GetProperty("Id"));
        foreach (var field in new[] { "Id", "Elo", "Skills" })
        {
            Assert.IsNull(typeof(CreateUserRequest).GetProperty(field));
        }
    }

    [TestMethod]
    public void CreateRequest_RequiresRoleAndLeavesAttributeValidationToService()
    {
        Assert.ThrowsExactly<ValidationException>(() => Request(null).ToCreation());
        Assert.AreEqual((Role)99, Request((Role)99).ToCreation().Role);
        Assert.AreEqual(" ", (Request(Role.Player) with { Name = " " }).ToCreation().Name);
    }

    [TestMethod]
    public void Response_MapsAllPublicFieldsWithoutPassword()
    {
        var input = Request(Role.Organizer).ToCreation();
        var user = new User(input.Name, input.LastName, input.Email, input.Nickname, TestCredentials.PasswordHash, input.BirthDate, input.Role);
        user.Id = 17;
        user.Elo = 1450;
        var response = UserResponse.FromEntity(user);
        Assert.AreEqual(user.Id, response.Id);
        Assert.AreEqual(user.Name, response.Name);
        Assert.AreEqual(user.LastName, response.LastName);
        Assert.AreEqual(user.Email, response.Email);
        Assert.AreEqual(user.Nickname, response.Nickname);
        Assert.AreEqual(user.BirthDate, response.BirthDate);
        Assert.AreEqual(user.Role, response.Role);
        Assert.AreEqual(user.Elo, response.Elo);
        Assert.IsNull(typeof(UserResponse).GetProperty("Password"));
        Assert.IsNull(typeof(UserResponse).GetProperty("PasswordHash"));
    }

    private static CreateUserRequest Request(Role? role) => new(
        "Juan", "Perez", "juan@example.com", "Juan123", "ValidPassword#123", new DateTime(2000, 1, 1), role);
}