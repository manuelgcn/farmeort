using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class UserUpdateTests
{
    private Mock<IUserRepository> repository = null!;
    private Mock<ITournamentRepository> tournaments = null!;
    private Mock<ISessionRepository> sessions = null!;
    private User target = null!;
    private User admin = null!;
    private IUserService service = null!;

    [TestInitialize]
    public void Initialize()
    {
        target = new User("Juan", "Perez", "juan@example.com", "Juan123", new IdentityPasswordHasher().Hash("ValidPassword#123"), new DateTime(2000, 1, 1), Role.Player)
        {
            Id = 7,
            Elo = 1537,
        };
        admin = new User("Admin", "Admin", "admin@example.com", "Admin123", new IdentityPasswordHasher().Hash("AdminPassword#123"), new DateTime(1990, 1, 1), Role.Administrator)
        {
            Id = 1,
        };
        repository = new Mock<IUserRepository>(MockBehavior.Strict);
        tournaments = new Mock<ITournamentRepository>(MockBehavior.Strict);
        tournaments.Setup(r => r.GetAll()).Returns([]);
        sessions = new Mock<ISessionRepository>(MockBehavior.Strict);
        repository.Setup(r => r.GetById(target.Id)).Returns(target);
        service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, tournaments.Object, sessions.Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());
    }

    [TestMethod]
    [DataRow(Role.Player, Role.Organizer)]
    [DataRow(Role.Organizer, Role.Player)]
    [DataRow(Role.Player, Role.Administrator)]
    [DataRow(Role.Administrator, Role.Player)]
    public void Update_ChangesAllEditableFieldsPreservingIdentityIdAndElo(Role oldRole, Role newRole)
    {
        target.Role = oldRole;
        var changes = Changes() with { Role = newRole, Password = "NewPassword#12345" };
        AllowUnique(changes);
        repository.Setup(r => r.Update(target));
        sessions.Setup(s => s.RemoveByUserId(target.Id));

        var result = service.Update(admin, target.Id, changes);

        Assert.AreSame(target, result);
        Assert.AreEqual(7, result.Id);
        Assert.AreEqual(1537, result.Elo);
        Assert.AreEqual(changes.Name, result.Name);
        Assert.AreEqual(changes.LastName, result.LastName);
        Assert.AreEqual(changes.Email, result.Email);
        Assert.AreEqual(changes.Nickname, result.Nickname);
        Assert.IsTrue(new IdentityPasswordHasher().Verify(changes.Password!, result.PasswordHash));
        Assert.AreEqual(changes.BirthDate, result.BirthDate);
        Assert.AreEqual(newRole, result.Role);
        repository.Verify(r => r.Update(target), Times.Once);
        repository.VerifyAll();
        repository.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Update_NullPasswordPreservesCurrentPasswordAndOwnUniqueFieldsAreAllowed()
    {
        var changes = Changes() with { Email = target.Email, Nickname = target.Nickname };
        var password = target.PasswordHash;
        AllowUnique(changes);
        repository.Setup(r => r.Update(target));

        service.Update(admin, target.Id, changes);

        Assert.AreEqual(password, target.PasswordHash);
        Assert.AreEqual(changes.Email, target.Email);
        Assert.AreEqual(changes.Nickname, target.Nickname);
        repository.Verify(r => r.ExistsByEmail(changes.Email, 7), Times.Once);
        repository.Verify(r => r.ExistsByNickname(changes.Nickname, 7), Times.Once);
        repository.Verify(r => r.Update(target), Times.Once);
    }

    [TestMethod]
    [DataRow("Name")]
    [DataRow("LastName")]
    [DataRow("Email")]
    [DataRow("Nickname")]
    [DataRow("BirthDate")]
    [DataRow("Role")]
    [DataRow("Password")]
    [DataRow("EmptyPassword")]
    public void Update_InvalidProposedStateLeavesEveryStoredFieldUnchanged(string field)
    {
        var before = Snapshot(target);
        var changes = field switch
        {
            "Name" => Changes() with { Name = " " },
            "LastName" => Changes() with { LastName = "x" },
            "Email" => Changes() with { Email = "invalid" },
            "Nickname" => Changes() with { Nickname = "invalid_nick" },
            "BirthDate" => Changes() with { BirthDate = DateTime.Today },
            "Role" => Changes() with { Role = (Role)99 },
            "Password" => Changes() with { Password = "invalid" },
            "EmptyPassword" => Changes() with { Password = "" },
            _ => throw new InvalidOperationException(),
        };

        Assert.ThrowsExactly<ValidationException>(() => service.Update(admin, target.Id, changes));

        Assert.AreEqual(before, Snapshot(target));
        repository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
        repository.Verify(r => r.GetById(7), Times.Once);
        repository.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Update_MissingUserThrowsNotFoundBeforeOtherChecks()
    {
        repository.Setup(r => r.GetById(99)).Returns((User?)null);
        Assert.ThrowsExactly<UserNotFoundException>(() => service.Update(admin, 99, Changes()));
        repository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void Update_SelfModificationThrowsExplicitSpanishConflictWithoutMutation()
    {
        var before = Snapshot(target);
        admin.Id = target.Id;
        var error = Assert.ThrowsExactly<SelfModificationException>(() => service.Update(admin, target.Id, Changes()));
        Assert.IsInstanceOfType<BusinessRuleException>(error);
        Assert.AreEqual("No puede modificarse a sí mismo.", error.Message);
        Assert.AreEqual(before, Snapshot(target));
        repository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
        repository.Verify(r => r.GetById(7), Times.Once);
        repository.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Update_DuplicateLeavesEveryStoredFieldUnchanged(bool email)
    {
        var before = Snapshot(target);
        var changes = Changes() with { Password = "NewPassword#12345" };
        repository.Setup(r => r.ExistsByEmail(changes.Email, 7)).Returns(email);
        if (!email)
        {
            repository.Setup(r => r.ExistsByNickname(changes.Nickname, 7)).Returns(true);
        }

        var error = Assert.Throws<BusinessRuleException>(() => service.Update(admin, 7, changes));

        Assert.AreEqual(email ? typeof(EmailAlreadyInUseException) : typeof(NicknameAlreadyInUseException), error.GetType());
        Assert.AreEqual(before, Snapshot(target));
        repository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

    [TestMethod]
    public void UpdateNewPasswordHashesOnceBeforeReplacingStoredHash()
    {
        var hasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        var changes = Changes() with { Password = "NewPassword#12345" };
        var expectedHash = new IdentityPasswordHasher().Hash(changes.Password);
        hasher.Setup(h => h.Hash(changes.Password)).Returns(expectedHash);
        service = new UserService(repository.Object, Mock.Of<IBattleRepository>(), tournaments.Object,
            Mock.Of<ISessionRepository>(), hasher.Object);
        AllowUnique(changes);
        repository.Setup(r => r.Update(target));

        service.Update(admin, target.Id, changes);

        Assert.AreEqual(expectedHash, target.PasswordHash);
        hasher.Verify(h => h.Hash(changes.Password), Times.Once);
        hasher.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Update_NewPasswordRevokesTheTargetUserSessions()
    {
        var changes = Changes() with { Password = "NewPassword#12345" };
        AllowUnique(changes);
        repository.Setup(r => r.Update(target));
        sessions.Setup(s => s.RemoveByUserId(target.Id));

        service.Update(admin, target.Id, changes);

        sessions.Verify(s => s.RemoveByUserId(target.Id), Times.Once);
        sessions.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Update_WithoutPasswordKeepsTheUserSessions()
    {
        var changes = Changes();
        AllowUnique(changes);
        repository.Setup(r => r.Update(target));

        service.Update(admin, target.Id, changes);

        sessions.VerifyNoOtherCalls();
    }

    private void AllowUnique(UserUpdate changes)
    {
        repository.Setup(r => r.ExistsByEmail(changes.Email, target.Id)).Returns(false);
        repository.Setup(r => r.ExistsByNickname(changes.Nickname, target.Id)).Returns(false);
    }

    private static UserUpdate Changes() => new(
        "Maria", "Lopez", "maria@example.com", "Maria456", null, new DateTime(1995, 2, 3), Role.Organizer);

    private static object Snapshot(User user) =>
        (user.Id, user.Name, user.LastName, user.Email, user.Nickname, user.PasswordHash, user.BirthDate, user.Role, user.Elo);

    [TestMethod]
    public void OmittedPasswordPreservesExactHashWithoutCallingHasher()
    {
        target.PasswordHash = new IdentityPasswordHasher().Hash("ValidPassword#123");
        var before = target.PasswordHash;
        var hasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        service = new UserService(repository.Object, Mock.Of<IBattleRepository>(), tournaments.Object,
            Mock.Of<ISessionRepository>(), hasher.Object);
        var changes = Changes();
        AllowUnique(changes);
        repository.Setup(r => r.Update(target));

        service.Update(admin, target.Id, changes);

        Assert.AreEqual(before, target.PasswordHash);
        hasher.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void HasherFailureLeavesEveryStoredFieldUnchanged()
    {
        var before = Snapshot(target);
        var changes = Changes() with { Password = "NewPassword#12345" };
        var hasher = new Mock<IPasswordHasher>();
        hasher.Setup(h => h.Hash(changes.Password)).Throws<InvalidOperationException>();
        service = new UserService(repository.Object, Mock.Of<IBattleRepository>(), tournaments.Object,
            Mock.Of<ISessionRepository>(), hasher.Object);
        AllowUnique(changes);

        Assert.ThrowsExactly<InvalidOperationException>(() => service.Update(admin, target.Id, changes));

        Assert.AreEqual(before, Snapshot(target));
        repository.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
    }

}