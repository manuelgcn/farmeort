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
    public void CreateRequest_MapsEditableFieldsThroughDomain(Role role)
    {
        var request = Request(role);
        var user = request.ToEntity();
        Assert.AreEqual(request.Name, user.Name);
        Assert.AreEqual(request.LastName, user.LastName);
        Assert.AreEqual(request.Email, user.Email);
        Assert.AreEqual(request.Nickname, user.Nickname);
        Assert.AreEqual(request.Password, user.Password);
        Assert.AreEqual(request.BirthDate, user.BirthDate);
        Assert.AreEqual(role, user.Role);
        Assert.AreEqual(0, user.Id);
        foreach (var field in new[] { "Id", "Elo", "Skills" })
        {
            Assert.IsNull(typeof(CreateUserRequest).GetProperty(field));
        }
    }

    [TestMethod]
    public void CreateRequest_RequiresRoleAndUsesDomainValidation()
    {
        Assert.ThrowsExactly<ValidationException>(() => Request(null).ToEntity());
        Assert.ThrowsExactly<ValidationException>(() => Request((Role)99).ToEntity());
        Assert.ThrowsExactly<ValidationException>(() => (Request(Role.Player) with { Name = " " }).ToEntity());
    }

    [TestMethod]
    public void Response_MapsAllPublicFieldsWithoutPassword()
    {
        var user = Request(Role.Organizer).ToEntity();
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
    }

    private static CreateUserRequest Request(Role? role) => new(
        "Juan", "Perez", "juan@example.com", "Juan123", "ValidPassword#123", new DateTime(2000, 1, 1), role);
}
