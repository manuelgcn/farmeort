using FarmeORT.Domain;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class RegistrationConcurrencyTests
{
    [TestMethod]
    public void AcceptedDuplicateIsRejectedEvenWhenSavingWithoutTheTournamentToken()
    {
        using var database = new RepositoryDatabase();
        var tournamentId = SeedTournament(database);
        using var first = database.NewContext();
        using var second = database.NewContext();
        var firstTournament = new TournamentRepository(first).GetById(tournamentId)!;
        var secondTournament = new TournamentRepository(second).GetById(tournamentId)!;
        firstTournament.Register(first.Users.Single(u => u.Nickname == "Player0"), []);
        secondTournament.Register(second.Users.Single(u => u.Nickname == "Player0"), []);

        // Aísla la garantía del índice: estos guardados omiten deliberadamente Update del torneo.
        first.SaveChanges();

        var exception = Assert.ThrowsExactly<DbUpdateException>(() => second.SaveChanges());
        Assert.IsInstanceOfType<SqliteException>(exception.InnerException);
        Assert.AreEqual(2067, ((SqliteException)exception.InnerException!).SqliteExtendedErrorCode);
        using var read = database.NewContext();
        Assert.HasCount(1, new TournamentRepository(read).GetById(tournamentId)!.Registrations);
    }

    private static int SeedTournament(RepositoryDatabase database, int accepted = 0)
    {
        using var context = database.NewContext();
        var organizer = RepositoryDatabase.Organizer();
        var players = Enumerable.Range(0, 5).Select(i => RepositoryDatabase.Player($"Player{i}")).ToArray();
        context.Add(organizer);
        context.AddRange(players);
        context.SaveChanges();
        var tournament = RepositoryDatabase.Tournament(organizer.Id);
        foreach (var player in players.Take(accepted))
        {
            tournament.Register(player, []);
        }

        return new TournamentRepository(context).Add(tournament).Id;
    }
}
