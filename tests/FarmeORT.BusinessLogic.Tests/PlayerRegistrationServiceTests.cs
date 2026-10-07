using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class PlayerRegistrationServiceTests
{
    [TestMethod]
    [DataRow(true, "EmailAlreadyInUseException", "El email ya está en uso.")]
    [DataRow(false, "NicknameAlreadyInUseException", "El nickname ya está en uso.")]
    public void Register_WithDuplicate_ThrowsSpecificExceptionWithoutPersisting(bool duplicateEmail, string expectedType, string expectedMessage)
    {
        var repository = new Mock<IUserRepository>(MockBehavior.Strict);
        repository.Setup(r => r.ExistsByEmail("juan@example.com", null)).Returns(duplicateEmail);
        if (!duplicateEmail)
        {
            repository.Setup(r => r.ExistsByNickname("Chopa123", null)).Returns(true);
        }

        var service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());
        var exception = Assert.Throws<BusinessRuleException>(() => service.Register(ValidPlayer()));

        Assert.AreEqual(expectedType, exception.GetType().Name);
        Assert.AreEqual(expectedMessage, exception.Message);
        repository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Register_WithValidData_ReturnsCreatedUser()
    {
        var repository = new Mock<IUserRepository>();
        var service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        var user = service.Register(ValidPlayer());

        Assert.IsNotNull(user);
        Assert.AreEqual("Juan", user.Name);
        Assert.AreEqual("Ciapessoni", user.LastName);
        Assert.AreEqual("juan@example.com", user.Email);
        Assert.AreEqual("Chopa123", user.Nickname);
        Assert.IsTrue(new IdentityPasswordHasher().Verify("ValidPassword#123", user.PasswordHash));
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
        var service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        var user = service.Register(ValidPlayer());

        Assert.IsNotNull(user);
        Assert.AreEqual(1, user.Id);
        Assert.AreSame(persistedUser, user);
        repository.Verify(r => r.Add(It.IsAny<User>()), Times.Once);
    }

    [TestMethod]
    public void Register_WithValidData_PreservesPlayerRole()
    {
        var repository = new Mock<IUserRepository>();
        User? persistedUser = null;
        repository.Setup(r => r.Add(It.IsAny<User>()))
            .Callback<User>(user => persistedUser = user);
        var service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        service.Register(ValidPlayer());

        Assert.IsNotNull(persistedUser);
        Assert.AreEqual(Role.Player, persistedUser.Role);
    }

    [TestMethod]
    public void Register_WithValidData_PreservesInitialElo()
    {
        var repository = new Mock<IUserRepository>();
        User? persistedUser = null;
        repository.Setup(r => r.Add(It.IsAny<User>()))
            .Callback<User>(user => persistedUser = user);
        var service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        service.Register(ValidPlayer());

        Assert.IsNotNull(persistedUser);
        Assert.AreEqual(1200, persistedUser.Elo);
    }

    [TestMethod]
    public void Register_WithValidData_PersistsUser()
    {
        var repository = new Mock<IUserRepository>();
        var service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        service.Register(ValidPlayer());

        repository.Verify(r => r.Add(It.IsAny<User>()), Times.Once);
    }

    [TestMethod]
    public void Register_WithExistingEmail_ThrowsSpecificException()
    {
        var repository = new Mock<IUserRepository>();
        repository.Setup(r => r.ExistsByEmail("juan@example.com", null)).Returns(true);
        var service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        var exception = Assert.Throws<BusinessRuleException>(() => service.Register(ValidPlayer()));
        Assert.AreEqual("EmailAlreadyInUseException", exception.GetType().Name);
    }

    [TestMethod]
    public void Register_WithExistingEmail_DoesNotPersistUser()
    {
        var repository = new Mock<IUserRepository>();
        repository.Setup(r => r.ExistsByEmail("juan@example.com", null)).Returns(true);
        var service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        try
        {
            service.Register(ValidPlayer());
        }
        catch (BusinessRuleException)
        {
            // Expected when the email is already in use.
        }

        repository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Register_WithExistingNickname_ThrowsSpecificException()
    {
        var repository = new Mock<IUserRepository>();
        repository.Setup(r => r.ExistsByEmail("juan@example.com", null)).Returns(false);
        repository.Setup(r => r.ExistsByNickname("Chopa123", null)).Returns(true);
        var service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        var exception = Assert.Throws<BusinessRuleException>(() => service.Register(ValidPlayer()));
        Assert.AreEqual("NicknameAlreadyInUseException", exception.GetType().Name);
    }

    [TestMethod]
    public void Register_WithExistingNickname_DoesNotPersistUser()
    {
        var repository = new Mock<IUserRepository>();
        repository.Setup(r => r.ExistsByEmail("juan@example.com", null)).Returns(false);
        repository.Setup(r => r.ExistsByNickname("Chopa123", null)).Returns(true);
        var service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        try
        {
            service.Register(ValidPlayer());
        }
        catch (BusinessRuleException)
        {
            // Expected when the nickname is already in use.
        }

        repository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }

    private static UserCreation ValidPlayer() => new(
        "Juan", "Ciapessoni", "juan@example.com", "Chopa123", "ValidPassword#123", new DateTime(2000, 1, 1), Role.Player);
}