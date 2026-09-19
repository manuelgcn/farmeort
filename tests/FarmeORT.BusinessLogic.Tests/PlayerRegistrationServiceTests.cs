using FarmeORT.Domain;
using FarmeORT.IDataAccess;
using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class PlayerRegistrationServiceTests
{
    [TestMethod]
    public void Register_WithValidData_CreatesUserWithPlayerRole()
    {
        var repository = new Mock<IUserRepository>();
        User? persistedUser = null;
        repository.Setup(r => r.Add(It.IsAny<User>()))
            .Callback<User>(user => persistedUser = user);
        var service = new PlayerRegistrationService(repository.Object);

        service.Register(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1));

        Assert.IsNotNull(persistedUser);
        Assert.AreEqual(Role.Player, persistedUser.Role);
    }

    [TestMethod]
    public void Register_WithValidData_CreatesUserWith1200Elo()
    {
        var repository = new Mock<IUserRepository>();
        User? persistedUser = null;
        repository.Setup(r => r.Add(It.IsAny<User>()))
            .Callback<User>(user => persistedUser = user);
        var service = new PlayerRegistrationService(repository.Object);

        service.Register(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1));

        Assert.IsNotNull(persistedUser);
        Assert.AreEqual(1200, persistedUser.Elo);
    }

    [TestMethod]
    public void Register_WithValidData_PersistsUser()
    {
        var repository = new Mock<IUserRepository>();
        var service = new PlayerRegistrationService(repository.Object);

        service.Register(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1));

        repository.Verify(r => r.Add(It.IsAny<User>()), Times.Once);
    }
}
