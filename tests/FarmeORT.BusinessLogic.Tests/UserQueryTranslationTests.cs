using System.Linq.Expressions;

using FarmeORT.DataAccess;
using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class UserQueryTranslationTests
{
    [TestMethod]
    [DataRow("ua", null, null, 1)]
    [DataRow(null, "er", null, 1)]
    [DataRow(null, null, "ua", 1)]
    [DataRow("JU", "pERE", "uAN", 1)]
    [DataRow("JU", "missing", null, 0)]
    [DataRow(null, null, null, 2)]
    public void FiltersExecuteInSqliteAndTranslateToSqlServer(string? name, string? lastName, string? nickname, int count)
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var context = new FarmeORTContext(new DbContextOptionsBuilder<FarmeORTContext>().UseSqlite(connection).Options);
        context.Database.EnsureCreated();
        context.Users.AddRange(
            new User("Juan", "Perez", "juan@example.com", "Juan123", "ValidPassword#123", new DateTime(2000, 1, 1), Role.Player),
            new User("Ana", "Lopez", "ana@example.com", "Ana123", "ValidPassword#123", new DateTime(2000, 1, 1), Role.Player));
        context.SaveChanges();
        Expression<Func<User, bool>>? captured = null;
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        users.Setup(r => r.GetAll(It.IsAny<Expression<Func<User, bool>>>()))
            .Returns((Expression<Func<User, bool>> predicate) =>
            {
                captured = predicate;
                return context.Users.Where(predicate).ToArray();
            });
        var service = new UserService(users.Object, new Mock<IBattleRepository>(MockBehavior.Strict).Object,
            new Mock<ITournamentRepository>(MockBehavior.Strict).Object, new Mock<ISessionRepository>(MockBehavior.Strict).Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());

        Assert.HasCount(count, service.GetAll(new UserFilter(name, lastName, nickname)).ToArray());
        Assert.IsNotNull(captured);
        using var sqlServer = new FarmeORTContext(new DbContextOptionsBuilder<FarmeORTContext>()
            .UseSqlServer("Server=unused;Database=translation;Trusted_Connection=True;TrustServerCertificate=True").Options);
        // Generate SQL without opening a connection; unsupported client expressions must fail here too.
        var sql = sqlServer.Users.Where(captured).ToQueryString();
        StringAssert.Contains(sql, "SELECT");
    }
}