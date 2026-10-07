using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class SessionServiceTests
{
    [TestMethod]
    public void Login_WithExactPasswordStoresAndReturnsSessionForExactUser()
    {
        var user = CreateUser();
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        var sessions = new Mock<ISessionRepository>(MockBehavior.Strict);
        users.Setup(repository => repository.GetByEmail("Juan@example.com")).Returns(user);
        sessions.Setup(repository => repository.Add(It.IsAny<Session>()));
        ISessionService service = new SessionService(users.Object, sessions.Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        var session = service.Login("Juan@example.com", "ValidPassword#123");

        Assert.AreSame(user, session.User);
        Assert.HasCount(32, Convert.FromHexString(session.Token));
        users.Verify(repository => repository.GetByEmail("Juan@example.com"), Times.Once);
        sessions.Verify(repository => repository.Add(session), Times.Once);
        users.VerifyNoOtherCalls();
        sessions.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow("unknown@example.com", "ValidPassword#123")]
    [DataRow("Juan@example.com", "WrongPassword#123")]
    [DataRow("Juan@example.com", "validPassword#123")]
    [DataRow("Juan@example.com", " ValidPassword#123 ")]
    [DataRow(null, "ValidPassword#123")]
    [DataRow("Juan@example.com", null)]
    [DataRow("", "ValidPassword#123")]
    [DataRow("Juan@example.com", "")]
    public void Login_WithInvalidCredentialsThrowsSameErrorWithoutPersisting(string? email, string? password)
    {
        var users = new Mock<IUserRepository>();
        var sessions = new Mock<ISessionRepository>(MockBehavior.Strict);
        users.Setup(repository => repository.GetByEmail("Juan@example.com")).Returns(CreateUser());
        var service = new SessionService(users.Object, sessions.Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        var exception = Assert.ThrowsExactly<UnauthorizedException>(() => service.Login(email, password));

        Assert.AreEqual("Credenciales inválidas.", exception.Message);
        sessions.Verify(repository => repository.Add(It.IsAny<Session>()), Times.Never);
        sessions.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void Login_PreservesPasswordWhitespace()
    {
        var user = CreateUser();
        user.PasswordHash = new IdentityPasswordHasher().Hash(" ValidPassword#123 ");
        var users = new Mock<IUserRepository>();
        var sessions = new Mock<ISessionRepository>();
        users.Setup(repository => repository.GetByEmail(user.Email)).Returns(user);
        var service = new SessionService(users.Object, sessions.Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        Assert.ThrowsExactly<UnauthorizedException>(() => service.Login(user.Email, "ValidPassword#123"));
        Assert.AreSame(user, service.Login(user.Email, " ValidPassword#123 ").User);
        sessions.Verify(repository => repository.Add(It.IsAny<Session>()), Times.Once);
    }

    [TestMethod]
    public void Login_TwiceCreatesDistinctSessionsAndTokens()
    {
        var user = CreateUser();
        var users = new Mock<IUserRepository>();
        var sessions = new Mock<ISessionRepository>();
        users.Setup(repository => repository.GetByEmail(user.Email)).Returns(user);
        var service = new SessionService(users.Object, sessions.Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        var first = service.Login(user.Email, "ValidPassword#123");
        var second = service.Login(user.Email, "ValidPassword#123");

        Assert.AreNotSame(first, second);
        Assert.AreNotEqual(first.Token, second.Token);
        Assert.AreSame(user, second.User);
        sessions.Verify(repository => repository.Add(first), Times.Once);
        sessions.Verify(repository => repository.Add(second), Times.Once);
    }

    [TestMethod]
    public void Logout_RemovesOnlyTargetAndPreventsFurtherAuthentication()
    {
        var user = CreateUser();
        var first = new Session("first", user);
        var second = new Session("second", user);
        var stored = new List<Session> { first, second };
        var sessions = new Mock<ISessionRepository>(MockBehavior.Strict);
        sessions.Setup(repository => repository.GetByToken(It.IsAny<string>()))
            .Returns((string token) => stored.SingleOrDefault(session => session.Token == token));
        sessions.Setup(repository => repository.Remove(first)).Callback(() => stored.Remove(first));
        var service = new SessionService(Mock.Of<IUserRepository>(), sessions.Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        service.Logout(first.Token);

        sessions.Verify(repository => repository.Remove(first), Times.Once);
        Assert.ThrowsExactly<UnauthorizedException>(() => service.GetUserByToken(first.Token));
        Assert.ThrowsExactly<UnauthorizedException>(() => service.Logout(first.Token));
        Assert.AreSame(user, service.GetUserByToken(second.Token));
        sessions.Verify(repository => repository.Remove(second), Times.Never);
    }

    [TestMethod]
    public void Logout_WithUnknownTokenThrowsWithoutRemoving()
    {
        var sessions = new Mock<ISessionRepository>();
        var service = new SessionService(Mock.Of<IUserRepository>(), sessions.Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        Assert.ThrowsExactly<UnauthorizedException>(() => service.Logout("unknown"));

        sessions.Verify(repository => repository.Remove(It.IsAny<Session>()), Times.Never);
    }

    [TestMethod]
    public void GetUserByToken_WithValidTokenReturnsExactUser()
    {
        var user = CreateUser();
        var sessions = new Mock<ISessionRepository>();
        sessions.Setup(repository => repository.GetByToken("token")).Returns(new Session("token", user));
        var service = new SessionService(Mock.Of<IUserRepository>(), sessions.Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        Assert.AreSame(user, service.GetUserByToken("token"));
    }

    [TestMethod]
    public void GetUserByToken_WithUnknownTokenThrows()
    {
        var service = new SessionService(Mock.Of<IUserRepository>(), Mock.Of<ISessionRepository>(), new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        Assert.ThrowsExactly<UnauthorizedException>(() => service.GetUserByToken("unknown"));
    }

    [TestMethod]
    public void LoginVerifiesOriginalPlaintextAgainstStoredHash()
    {
        var user = CreateUser();
        user.PasswordHash = new IdentityPasswordHasher().Hash("ValidPassword#123");
        var users = new Mock<IUserRepository>();
        var sessions = new Mock<ISessionRepository>();
        users.Setup(r => r.GetByEmail(user.Email)).Returns(user);
        var service = new SessionService(users.Object, sessions.Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        Assert.AreSame(user, service.Login(user.Email, "ValidPassword#123").User);
        sessions.Verify(r => r.Add(It.IsAny<Session>()), Times.Once);
    }

    private static User CreateUser() => new("Juan", "Perez", "Juan@example.com", "Juan123",
        new IdentityPasswordHasher().Hash("ValidPassword#123"), new DateTime(2000, 1, 1), Role.Player);

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void StoredHashAndMalformedHashCannotBeUsedAsCredentials(bool malformed)
    {
        var user = CreateUser();
        if (malformed)
        {
            user.PasswordHash = "not-an-identity-hash";
        }
        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetByEmail(user.Email)).Returns(user);
        var sessions = new Mock<ISessionRepository>(MockBehavior.Strict);
        var service = new SessionService(users.Object, sessions.Object, new IdentityPasswordHasher());

        var error = Assert.ThrowsExactly<UnauthorizedException>(() => service.Login(user.Email, user.PasswordHash));

        Assert.AreEqual("Credenciales inválidas.", error.Message);
        sessions.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void LoginUsesVerifierWithoutHashingOrChangingStoredHash()
    {
        var user = CreateUser();
        var originalHash = user.PasswordHash;
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        users.Setup(r => r.GetByEmail(user.Email)).Returns(user);
        var hasher = new Mock<IPasswordHasher>(MockBehavior.Strict);
        hasher.Setup(h => h.Verify("ValidPassword#123", originalHash)).Returns(true);
        var sessions = new Mock<ISessionRepository>();
        var service = new SessionService(users.Object, sessions.Object, hasher.Object);

        service.Login(user.Email, "ValidPassword#123");

        Assert.AreEqual(originalHash, user.PasswordHash);
        hasher.Verify(h => h.Verify("ValidPassword#123", originalHash), Times.Once);
        hasher.VerifyNoOtherCalls();
        users.Verify(r => r.GetByEmail(user.Email), Times.Once);
        users.VerifyNoOtherCalls();
    }

}