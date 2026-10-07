using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class UserQueryTests
{
    [TestMethod]
    public void GetById_ReturnsExactUser()
    {
        var repository = new Mock<IUserRepository>(MockBehavior.Strict);
        var user = Users()[0];
        repository.Setup(r => r.GetById(7)).Returns(user);
        IUserService service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());
        Assert.AreSame(user, service.GetById(7));
    }

    [TestMethod]
    public void GetById_MissingThrowsSpecializedNotFound()
    {
        var service = new UserService(new Mock<IUserRepository>().Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());
        var error = Assert.ThrowsExactly<UserNotFoundException>(() => service.GetById(99));
        Assert.IsInstanceOfType<NotFoundException>(error);
    }

    [TestMethod]
    [DataRow(null, null, null, 3)]
    [DataRow("uan", null, null, 1)]
    [DataRow(null, "ere", null, 2)]
    [DataRow(null, null, "hop", 2)]
    [DataRow("JU", "PEREZ", "CHOPA", 1)]
    [DataRow(null, "Perez", "Chopa", 1)]
    [DataRow("Ana", "Perez", "Chopa", 0)]
    [DataRow("missing", null, null, 0)]
    [DataRow("", "", "", 3)]
    public void GetAll_AppliesCaseInsensitivePartialAndFilters(string? name, string? lastName, string? nickname, int expected)
    {
        var repository = new Mock<IUserRepository>(MockBehavior.Strict);
        var users = Users();
        repository.Setup(r => r.GetAll(It.IsAny<Expression<Func<User, bool>>>()))
            .Returns((Expression<Func<User, bool>> predicate) => users.AsQueryable().Where(predicate).ToArray());
        IUserService service = new UserService(repository.Object, new Moq.Mock<FarmeORT.IDataAccess.IBattleRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ITournamentRepository>(Moq.MockBehavior.Strict).Object, new Moq.Mock<FarmeORT.IDataAccess.ISessionRepository>(Moq.MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        var result = service.GetAll(new UserFilter(name, lastName, nickname)).ToArray();

        Assert.HasCount(expected, result);
        if (expected == 1)
        {
            Assert.AreSame(users[0], result[0]);
        }
        repository.Verify(r => r.GetAll(It.IsAny<Expression<Func<User, bool>>>()), Times.Once);
    }

    private static User[] Users() =>
    [
        new("Juan", "Perez", "juan@example.com", "Chopa123", "ValidPassword#123", new DateTime(2000, 1, 1), Role.Player),
        new("Ana", "Perez", "ana@example.com", "Ana123", "ValidPassword#123", new DateTime(2000, 1, 1), Role.Organizer),
        new("Maria", "Lopez", "maria@example.com", "Chopa456", "ValidPassword#123", new DateTime(2000, 1, 1), Role.Administrator),
    ];
}