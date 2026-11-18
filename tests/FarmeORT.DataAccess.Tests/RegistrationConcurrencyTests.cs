using FarmeORT.Domain;
using FarmeORT.Exceptions;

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
        secondTournament.Name = "Cambio que debe revertirse";

        // Aísla la garantía del índice: estos guardados omiten deliberadamente Update del torneo.
        first.SaveChanges();

        DbUpdateException? databaseFailure = null;
        second.SaveChangesFailed += (_, args) => databaseFailure = args.Exception as DbUpdateException;
        var exception = Assert.ThrowsExactly<PlayerAlreadyRegisteredException>(() => second.SaveChanges());
        Assert.AreEqual("El jugador ya tiene una inscripción aceptada en el torneo.", exception.Message);
        Assert.IsInstanceOfType<SqliteException>(databaseFailure!.InnerException);
        Assert.AreEqual(2067, ((SqliteException)databaseFailure.InnerException!).SqliteExtendedErrorCode);
        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(tournamentId)!;
        Assert.HasCount(1, saved.Registrations);
        Assert.AreEqual(firstTournament.Name, saved.Name);
    }

    [TestMethod]
    public void OnlyOneRegistrationCanTakeTheLastSlotAndTheStaleInsertIsRolledBack()
    {
        using var database = new RepositoryDatabase();
        var tournamentId = SeedTournament(database, accepted: 3);
        using var first = database.NewContext();
        using var second = database.NewContext();
        var firstRepository = new TournamentRepository(first);
        var secondRepository = new TournamentRepository(second);
        var firstTournament = firstRepository.GetById(tournamentId)!;
        var staleTournament = secondRepository.GetById(tournamentId)!;
        Assert.AreEqual(firstTournament.ConcurrencyToken, staleTournament.ConcurrencyToken);
        var winner = first.Users.Single(u => u.Nickname == "Player3");
        var rejected = second.Users.Single(u => u.Nickname == "Player4");
        firstTournament.Register(winner, []);
        staleTournament.Register(rejected, []);

        firstRepository.Update(firstTournament);

        Assert.ThrowsExactly<ConcurrentModificationException>(() => secondRepository.Update(staleTournament));
        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(tournamentId)!;
        Assert.AreEqual(firstTournament.ConcurrencyToken, saved.ConcurrencyToken);
        Assert.AreEqual(saved.Capacity, saved.Registrations.Count(r => r.Status == RegistrationStatus.Accepted));
        Assert.HasCount(4, read.Registrations.ToList());
        Assert.IsTrue(saved.Registrations.Any(r => r.Player.Id == winner.Id));
        Assert.IsFalse(saved.Registrations.Any(r => r.Player.Id == rejected.Id));
    }

    [TestMethod]
    public void ConcurrentRegistrationsOfTheSamePlayerPersistOnlyOneAcceptedRegistration()
    {
        using var database = new RepositoryDatabase();
        var tournamentId = SeedTournament(database);
        using var first = database.NewContext();
        using var second = database.NewContext();
        var firstRepository = new TournamentRepository(first);
        var secondRepository = new TournamentRepository(second);
        var firstTournament = firstRepository.GetById(tournamentId)!;
        var staleTournament = secondRepository.GetById(tournamentId)!;
        firstTournament.Register(first.Users.Single(u => u.Nickname == "Player0"), []);
        staleTournament.Register(second.Users.Single(u => u.Nickname == "Player0"), []);
        firstRepository.Update(firstTournament);

        // Según el orden de comandos, puede rechazar el token o el índice único.
        var failure = Assert.Throws<Exception>(() => secondRepository.Update(staleTournament));
        Assert.IsTrue(failure is ConcurrentModificationException or PlayerAlreadyRegisteredException);

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(tournamentId)!;
        Assert.AreEqual(firstTournament.ConcurrencyToken, saved.ConcurrencyToken);
        Assert.HasCount(1, saved.Registrations);
        Assert.AreEqual(RegistrationStatus.Accepted, saved.Registrations.Single().Status);
        Assert.HasCount(1, read.Registrations.ToList());
    }

    [TestMethod]
    [DataRow(RegistrationStatus.Cancelled)]
    [DataRow(RegistrationStatus.Eliminated)]
    public void NonAcceptedHistoryDoesNotPreventANewAcceptedRegistration(RegistrationStatus historyStatus)
    {
        using var database = new RepositoryDatabase();
        var tournamentId = SeedTournament(database, accepted: 1);
        for (var i = 0; i < 2; i++)
        {
            using (var context = database.NewContext())
            {
                var repository = new TournamentRepository(context);
                var tournament = repository.GetById(tournamentId)!;
                var current = tournament.Registrations.Single(r => r.Status == RegistrationStatus.Accepted);
                if (historyStatus == RegistrationStatus.Cancelled)
                {
                    tournament.CancelRegistration(current.Id, current.Player);
                }
                else
                {
                    current.Eliminate();
                }

                repository.Update(tournament);
            }

            using var registrationContext = database.NewContext();
            var registrations = new TournamentRepository(registrationContext);
            var saved = registrations.GetById(tournamentId)!;
            saved.Register(saved.Registrations.First().Player, []);
            registrations.Update(saved);
        }

        using var read = database.NewContext();
        var history = new TournamentRepository(read).GetById(tournamentId)!.Registrations;
        Assert.AreEqual(2, history.Count(r => r.Status == historyStatus));
        Assert.AreEqual(1, history.Count(r => r.Status == RegistrationStatus.Accepted));
        var statuses = read.Database.SqlQueryRaw<string>("SELECT Status AS Value FROM Registrations").ToList();
        Assert.AreEqual(1, statuses.Count(s => s == "Accepted"));
        Assert.AreEqual(2, statuses.Count(s => s == historyStatus.ToString()));
    }

    [TestMethod]
    public void SamePlayerCanHaveAcceptedRegistrationsInDifferentTournaments()
    {
        using var database = new RepositoryDatabase();
        var tournamentId = SeedTournament(database, accepted: 1);
        using (var context = database.NewContext())
        {
            var original = new TournamentRepository(context).GetById(tournamentId)!;
            var other = RepositoryDatabase.Tournament(original.OrganizerId, "OTHER2026");
            other.Register(original.Registrations.Single().Player, []);
            new TournamentRepository(context).Add(other);
        }

        using var read = database.NewContext();
        Assert.AreEqual(2, read.Registrations.Count(r => r.Status == RegistrationStatus.Accepted));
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