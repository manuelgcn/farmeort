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
public sealed class TournamentQueryTranslationTests
{
    [TestMethod]
    [DataRow(null, null, false, 1)]
    [DataRow("primav", null, false, 1)]
    [DataRow(null, 5, false, 1)]
    [DataRow(null, 9, false, 0)]
    [DataRow(null, null, true, 2)]
    [DataRow("TORNEO", 5, true, 2)]
    public void FiltersExecuteInSqliteAndTranslateToSqlServer(string? name, int? mandatorySkillId, bool authenticated, int count)
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var context = new FarmeORTContext(new DbContextOptionsBuilder<FarmeORTContext>().UseSqlite(connection).Options);
        context.Database.EnsureCreated();
        var organizer = new User("Ana", "Organizadora", "ana@farmeort.com", "AnaOrganiza", "ClaveSegura#2026",
            new DateTime(1995, 5, 10), Role.Organizer);
        context.Users.Add(organizer);
        context.SaveChanges();
        var spring = Tournament("AURA2026", "Torneo de primavera", organizer.Id);
        var cancelled = Tournament("CANCEL2026", "Torneo cancelado", organizer.Id);
        cancelled.Cancel();
        context.Tournaments.AddRange(spring, cancelled);
        context.SaveChanges();
        Expression<Func<Tournament, bool>>? captured = null;
        var tournaments = new Mock<ITournamentRepository>(MockBehavior.Strict);
        tournaments.Setup(r => r.GetAll(It.IsAny<Expression<Func<Tournament, bool>>>()))
            .Returns((Expression<Func<Tournament, bool>> predicate) =>
            {
                captured = predicate;
                return context.Tournaments.Where(predicate).ToArray();
            });
        var users = new Mock<IUserRepository>();
        users.Setup(r => r.GetByIdIncludingDeleted(organizer.Id)).Returns(organizer);
        var service = new TournamentService(tournaments.Object, users.Object,
            Mock.Of<ISkillRepository>(), Mock.Of<IPlayerSkillRepository>(), Mock.Of<IEloRuleRepository>(), new TournamentTestTransactions(), Mock.Of<IAuditLogger>());
        var today = DateOnly.FromDateTime(DateTime.Today);
        var filter = new TournamentFilter(null, today, today.AddDays(30), name, mandatorySkillId);

        Assert.HasCount(count, service.GetAll(filter, authenticated ? organizer : null).ToArray());
        Assert.IsNotNull(captured);
        using var sqlServer = new FarmeORTContext(new DbContextOptionsBuilder<FarmeORTContext>()
            .UseSqlServer("Server=unused;Database=translation;Trusted_Connection=True;TrustServerCertificate=True").Options);
        // Generate SQL without opening a connection; unsupported client expressions must fail here too.
        var sql = sqlServer.Tournaments.Where(captured).ToQueryString();
        StringAssert.Contains(sql, "SELECT");
    }

    private static Tournament Tournament(string code, string name, int organizerId)
    {
        var tournament = new Tournament
        {
            Code = code,
            Name = name,
            Description = "Torneo abierto a todos los jugadores",
            Capacity = 8,
            OrganizerId = organizerId,
            EloRuleId = 1,
            RequiredSkillIds = [5],
        };
        var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
        tournament.SetDates(startDate, startDate.AddDays(2));

        return tournament;
    }
}