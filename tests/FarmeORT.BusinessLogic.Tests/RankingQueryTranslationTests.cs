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
public sealed class RankingQueryTranslationTests
{
    [TestMethod]
    [DataRow(false, 2)]
    [DataRow(true, 1)]
    public void PlayerFilterExecutesInSqliteAndTranslatesToSqlServer(bool filterByTournament, int count)
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var context = new FarmeORTContext(new DbContextOptionsBuilder<FarmeORTContext>().UseSqlite(connection).Options);
        context.Database.EnsureCreated();
        var registered = Player("Juan", "juan@example.com", "Juan123");
        context.Users.AddRange(registered, Player("Ana", "ana@example.com", "Ana123"),
            new User("Org", "Anizador", "org@example.com", "Org123", "ValidPassword#123", new DateTime(2000, 1, 1),
                Role.Organizer));
        context.SaveChanges();
        var tournament = new Tournament { Id = 7 };
        tournament.Registrations.Add(new Registration(registered));
        var tournaments = new Mock<ITournamentRepository>();
        tournaments.Setup(r => r.GetById(7)).Returns(tournament);
        Expression<Func<User, bool>>? captured = null;
        var users = new Mock<IUserRepository>(MockBehavior.Strict);
        users.Setup(r => r.GetAll(It.IsAny<Expression<Func<User, bool>>>()))
            .Returns((Expression<Func<User, bool>> predicate) =>
            {
                captured = predicate;
                return context.Users.Where(predicate).ToArray();
            });
        var statistics = new Mock<IRankingStatisticsProvider>();
        statistics.Setup(s => s.GetByPlayerIds(It.IsAny<IReadOnlyCollection<int>>()))
            .Returns((IReadOnlyCollection<int> ids) => ids.ToDictionary(id => id, _ => new RankingStatistics(0, 0)));
        var service = new RankingService(users.Object, tournaments.Object, statistics.Object);

        Assert.HasCount(count, service.GetRanking(tournamentId: filterByTournament ? 7 : null));
        Assert.IsNotNull(captured);
        using var sqlServer = new FarmeORTContext(new DbContextOptionsBuilder<FarmeORTContext>()
            .UseSqlServer("Server=unused;Database=translation;Trusted_Connection=True;TrustServerCertificate=True").Options);
        // Generate SQL without opening a connection; unsupported client expressions must fail here too.
        var sql = sqlServer.Users.Where(captured).ToQueryString();
        StringAssert.Contains(sql, "SELECT");
    }

    private static User Player(string name, string email, string nickname) =>
        new(name, "Perez", email, nickname, "ValidPassword#123", new DateTime(2000, 1, 1), Role.Player);
}