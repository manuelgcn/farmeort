using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class PlayerRegistrationServiceTests
{
    [TestMethod]
    public void Register_WithValidData_ReturnsCreatedUser()
    {
        var repository = new Mock<IUserRepository>();
        var service = new PlayerRegistrationService(repository.Object);

        var user = service.Register(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1));

        Assert.IsNotNull(user);
        Assert.AreEqual("Juan", user.Name);
        Assert.AreEqual("Ciapessoni", user.LastName);
        Assert.AreEqual("juan@example.com", user.Email);
        Assert.AreEqual("Chopa123", user.Nickname);
        Assert.AreEqual("ValidPassword#123", user.Password);
        Assert.AreEqual(new DateTime(2000, 1, 1), user.BirthDate);
        Assert.AreEqual(Role.Player, user.Role);
        Assert.AreEqual(1200, user.Elo);
    }

    [TestMethod]
    public void Register_WithValidData_ReturnsUserPersistedByRepository()
    {
        var repository = new Mock<IUserRepository>();
        User? persistedUser = null;
        repository.Setup(r => r.Add(It.IsAny<User>()))
            .Callback<User>(user =>
            {
                user.Id = 1;
                persistedUser = user;
            });
        var service = new PlayerRegistrationService(repository.Object);

        var user = service.Register(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1));

        Assert.IsNotNull(user);
        Assert.AreEqual(1, user.Id);
        Assert.AreSame(persistedUser, user);
        repository.Verify(r => r.Add(It.IsAny<User>()), Times.Once);
    }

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

    [TestMethod]
    public void Register_WithExistingEmail_ThrowsBusinessRuleException()
    {
        var repository = new Mock<IUserRepository>();
        repository.Setup(r => r.ExistsByEmail("juan@example.com")).Returns(true);
        var service = new PlayerRegistrationService(repository.Object);

        Assert.ThrowsExactly<BusinessRuleException>(() => service.Register(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1)));
    }

    [TestMethod]
    public void Register_WithExistingEmail_DoesNotPersistUser()
    {
        var repository = new Mock<IUserRepository>();
        repository.Setup(r => r.ExistsByEmail("juan@example.com")).Returns(true);
        var service = new PlayerRegistrationService(repository.Object);

        try
        {
            service.Register(
                name: "Juan",
                lastName: "Ciapessoni",
                email: "juan@example.com",
                nickname: "Chopa123",
                password: "ValidPassword#123",
                birthDate: new DateTime(2000, 1, 1));
        }
        catch (BusinessRuleException)
        {
            // Expected when the email is already in use.
        }

        repository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Register_WithExistingNickname_ThrowsBusinessRuleException()
    {
        var repository = new Mock<IUserRepository>();
        repository.Setup(r => r.ExistsByEmail("juan@example.com")).Returns(false);
        repository.Setup(r => r.ExistsByNickname("Chopa123")).Returns(true);
        var service = new PlayerRegistrationService(repository.Object);

        Assert.ThrowsExactly<BusinessRuleException>(() => service.Register(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1)));
    }

    [TestMethod]
    public void Register_WithExistingNickname_DoesNotPersistUser()
    {
        var repository = new Mock<IUserRepository>();
        repository.Setup(r => r.ExistsByEmail("juan@example.com")).Returns(false);
        repository.Setup(r => r.ExistsByNickname("Chopa123")).Returns(true);
        var service = new PlayerRegistrationService(repository.Object);

        try
        {
            service.Register(
                name: "Juan",
                lastName: "Ciapessoni",
                email: "juan@example.com",
                nickname: "Chopa123",
                password: "ValidPassword#123",
                birthDate: new DateTime(2000, 1, 1));
        }
        catch (BusinessRuleException)
        {
            // Expected when the nickname is already in use.
        }

        repository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }
}