using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class UserCreationTests
{
    [TestMethod]
    [DataRow(Role.Player, 1200)]
    [DataRow(Role.Organizer, 1200)]
    [DataRow(Role.Administrator, 1200)]
    public void Create_PersistsRoleAndInitialEloAndReturnsStoredUser(Role role, int elo)
    {
        var repository = new Mock<IUserRepository>(MockBehavior.Strict);
        var user = ValidUser(role);
        repository.Setup(r => r.ExistsByEmail(user.Email, null)).Returns(false);
        repository.Setup(r => r.ExistsByNickname(user.Nickname, null)).Returns(false);
        repository.Setup(r => r.Add(It.IsAny<User>())).Callback<User>(stored => stored.Id = 12);
        IUserService service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        var result = service.Create(user);

        Assert.AreEqual(user.Email, result.Email);
        Assert.AreEqual(12, result.Id);
        Assert.AreEqual(role, result.Role);
        Assert.AreEqual(elo, result.Elo);
        repository.Verify(r => r.Add(It.IsAny<User>()), Times.Once);
        repository.VerifyAll();
        repository.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Create_DuplicateThrowsSpecializedConflictWithoutAdding(bool email)
    {
        var repository = new Mock<IUserRepository>(MockBehavior.Strict);
        var user = ValidUser(Role.Organizer);
        repository.Setup(r => r.ExistsByEmail(user.Email, null)).Returns(email);
        if (!email)
        {
            repository.Setup(r => r.ExistsByNickname(user.Nickname, null)).Returns(true);
        }

        var service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());
        var exception = Assert.Throws<BusinessRuleException>(() => service.Create(user));

        Assert.AreEqual(email ? typeof(EmailAlreadyInUseException) : typeof(NicknameAlreadyInUseException), exception.GetType());
        repository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void CreatePersistsOnlyHashOfOriginalPlaintext()
    {
        var repository = new Mock<IUserRepository>();
        User? stored = null;
        repository.Setup(r => r.Add(It.IsAny<User>())).Callback<User>(u => stored = u);
        var service = new UserService(repository.Object, Mock.Of<IBattleRepository>(),
            Mock.Of<ITournamentRepository>(), Mock.Of<ISessionRepository>(), new FarmeORT.BusinessLogic.IdentityPasswordHasher());
        var input = ValidUser(Role.Player);

        service.Create(input);

        Assert.IsNotNull(stored);
        Assert.IsNull(typeof(User).GetProperty("Password"));
        var hash = (string)typeof(User).GetProperty("PasswordHash")!.GetValue(stored)!;
        Assert.AreNotEqual(input.Password, hash);
        Assert.IsTrue(new IdentityPasswordHasher().Verify(input.Password, hash));
    }

    private static UserCreation ValidUser(Role role) => new(
        "Juan", "Perez", "juan@example.com", "Juan123", "ValidPassword#123", new DateTime(2000, 1, 1), role);

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("short")]
    [DataRow("validpassword#123")]
    public void InvalidPlaintextIsRejectedBeforeHashingOrPersisting(string? password)
    {
        var hasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var repository = new Mock<IUserRepository>(MockBehavior.Strict);
        var service = new UserService(repository.Object, Mock.Of<IBattleRepository>(),
            Mock.Of<ITournamentRepository>(), Mock.Of<ISessionRepository>(), hasher.Object);

        Assert.ThrowsExactly<ValidationException>(() =>
            service.Create(ValidUser(Role.Player) with { Password = password! }));

        hasher.VerifyNoOtherCalls();
        repository.VerifyNoOtherCalls();
    }

}