using FarmeORT.DataAccess;
using FarmeORT.Domain;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class BattleResolutionPersistenceTests
{
    private const string VerdictComment = "Ganó por una mejor demostración de aura.";

    [TestMethod]
    public void StaleResolutionPersistsNeitherVerdictNorRegistrationNorPlayerElo()
    {
        using var database = new BattleDatabase();
        using var staleContext = database.NewContext();
        var staleRepository = new TournamentRepository(staleContext);
        var staleTournament = staleRepository.GetByBattleId(database.BattleId)!;
        Guid currentToken;
        using (var concurrentContext = database.NewContext())
        {
            var concurrentRepository = new TournamentRepository(concurrentContext);
            var current = concurrentRepository.GetById(staleTournament.Id)!;
            current.Name = "Cambio concurrente";
            concurrentRepository.Update(current);
            currentToken = current.ConcurrencyToken;
        }

        var service = new BattleService(staleRepository, new PlayerSkillRepository(staleContext),
            new UserRepository(staleContext), new StandardEloCalculator());

        Assert.ThrowsExactly<DbUpdateConcurrencyException>(() =>
            service.Resolve(database.BattleId, database.OrganizerId, database.WinnerId, VerdictComment));

        using var read = database.NewContext();
        var savedTournament = new TournamentRepository(read).GetByBattleId(database.BattleId)!;
        Assert.AreEqual("Cambio concurrente", savedTournament.Name);
        Assert.AreEqual(currentToken, savedTournament.ConcurrencyToken);
        var savedBattle = savedTournament.GetRounds().Single().Battles.Single(b => b.Id == database.BattleId);
        Assert.AreEqual(BattleStatus.Pending, savedBattle.Status);
        Assert.IsNull(savedBattle.Winner);
        Assert.IsNull(savedBattle.VerdictComment);
        Assert.IsNull(savedBattle.FinishedAt);
        foreach (var participant in savedBattle.Participants)
        {
            Assert.AreEqual(RegistrationStatus.Accepted, participant.Registration.Status);
            Assert.AreEqual(User.InitialElo, participant.Registration.Player.Elo);
            Assert.AreEqual(User.InitialElo, participant.EloBefore);
            Assert.IsNull(participant.EloAfter);
        }

        Assert.IsTrue(read.Users.Where(u => u.Role == Role.Player).All(u => u.Elo == User.InitialElo));
    }

    private sealed class BattleDatabase : IDisposable
    {
        private readonly SqliteConnection connection = new("Data Source=:memory:");

        public BattleDatabase()
        {
            connection.Open();
            using var seed = NewContext();
            seed.Database.EnsureCreated();
            var organizer = CreateUser("Organizer", Role.Organizer);
            var players = Enumerable.Range(0, 4).Select(i => CreateUser($"Player{i}", Role.Player)).ToArray();
            seed.Add(organizer);
            seed.AddRange(players);
            seed.SaveChanges();
            var tournament = new Tournament
            {
                Code = "AURA2026",
                Name = "Copa del Aura",
                Description = "Torneo para verificar persistencia atómica de fallos.",
                Capacity = 4,
                OrganizerId = organizer.Id,
            };
            var today = DateOnly.FromDateTime(DateTime.Today);
            tournament.SetDates(today, today.AddDays(7));
            foreach (var player in players)
            {
                tournament.Register(player, []);
            }

            var repository = new TournamentRepository(seed);
            repository.Add(tournament);
            var registrations = tournament.Registrations;
            var round = tournament.Start([
                new Battle(registrations[0], registrations[1], firstPlaysFirst: true),
                new Battle(registrations[2], registrations[3], firstPlaysFirst: true),
            ]);
            repository.Update(tournament);
            BattleId = round.Battles.First().Id;
            OrganizerId = organizer.Id;
            WinnerId = players[0].Id;
        }

        public int BattleId { get; }
        public int OrganizerId { get; }
        public int WinnerId { get; }

        public FarmeORTContext NewContext() =>
            new(new DbContextOptionsBuilder<FarmeORTContext>().UseSqlite(connection).Options);

        public void Dispose() => connection.Dispose();

        private static User CreateUser(string nickname, Role role) =>
            new("Ana", "Prueba", $"{nickname}@example.com", nickname, "TestPassword#123",
                new DateTime(1995, 5, 10), role);
    }
}
