using FarmeORT.DataAccess;
using FarmeORT.Domain;
using FarmeORT.Exceptions;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class CrossTournamentEloPersistenceTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public void ResolutionsInDifferentTournamentsMustNotLoseSharedPlayerElo()
    {
        using var database = new SharedPlayerDatabase();
        using var stale = database.NewContext();
        using var first = database.NewContext();
        stale.SavingChanges += (_, _) =>
        {
            stale.ChangeTracker.DetectChanges();
            var user = stale.Users.Local.Single(u => u.Id == database.SharedPlayerId);
            TestContext.WriteLine($"Fallo B antes del SQL: User.State={stale.Entry(user).State}; Elo.IsModified={stale.Entry(user).Property(u => u.Elo).IsModified}.");
            ResolveFirstAndCheckDatabase(first, database);
        };
        ConcurrentModificationException? conflict = null;

        try
        {
            Battles(stale).Resolve(database.SecondBattleId, database.OrganizerId, database.SharedPlayerId, "Ganó la segunda batalla.");
        }
        catch (ConcurrentModificationException exception)
        {
            conflict = exception;
        }

        using var read = database.NewContext();
        var (firstTournament, firstBattle) = LoadBattle(read, database.FirstBattleId);
        var (secondTournament, secondBattle) = LoadBattle(read, database.SecondBattleId);
        WriteObservedState(read, database, firstBattle, secondBattle, conflict);
        AssertFirstVerdict(read, database, firstTournament, firstBattle);
        Assert.AreEqual(TournamentStatus.InProgress, secondTournament.Status);
        Assert.AreEqual(2, read.Rounds.Count());
        Assert.AreEqual(4, read.Battles.Count());
        Assert.AreEqual(8, read.BattleParticipants.Count());
        if (conflict is not null)
        {
            // Rechazar todo el segundo fallo es válido; no se impone una estrategia de solución.
            Assert.AreEqual(database.SecondToken, secondTournament.ConcurrencyToken);
            Assert.AreEqual(BattleStatus.Pending, secondBattle.Status);
            Assert.IsNull(secondBattle.Winner);
            Assert.IsNull(secondBattle.FinishedAt);
            Assert.IsNull(secondBattle.VerdictComment);
            Assert.IsTrue(secondTournament.Registrations.All(r => r.Status == RegistrationStatus.Accepted));
            Assert.IsTrue(secondBattle.Participants.All(p => p.EloBefore == 1200 && p.EloAfter == null));
            Assert.AreEqual(1200, read.Users.Single(u => u.Id == database.SecondRivalId).Elo);
            Assert.AreEqual(1216, read.Users.Single(u => u.Id == database.SharedPlayerId).Elo);
        }
        else
        {
            Assert.AreNotEqual(database.SecondToken, secondTournament.ConcurrencyToken);
            Assert.AreEqual(BattleStatus.Finished, secondBattle.Status);
            Assert.AreEqual(database.SharedPlayerId, secondBattle.Winner!.Registration.Player.Id);
            Assert.AreEqual("Ganó la segunda batalla.", secondBattle.VerdictComment);
            Assert.IsNotNull(secondBattle.FinishedAt);
            Assert.AreEqual(RegistrationStatus.Accepted, secondBattle.Winner.Registration.Status);
            Assert.AreEqual(RegistrationStatus.Eliminated,
                secondBattle.Participants.Single(p => p.Registration.Player.Id == database.SecondRivalId).Registration.Status);
            // Si ambos fallos se confirman, el segundo debe calcular con el ELO ya actualizado.
            Assert.AreEqual(1231, read.Users.Single(u => u.Id == database.SharedPlayerId).Elo,
                "Se perdió el ELO del primer fallo aunque ambos veredictos quedaron confirmados.");
            Assert.AreEqual(1185, read.Users.Single(u => u.Id == database.SecondRivalId).Elo);
            Assert.AreEqual(1216, secondBattle.Winner.EloBefore);
            Assert.AreEqual(1231, secondBattle.Winner.EloAfter);
        }
    }

    [TestMethod]
    public void NonEloTournamentCancellationMustNotOverwriteNewerSharedPlayerElo()
    {
        using var database = new SharedPlayerDatabase();
        using var stale = database.NewContext();
        using var first = database.NewContext();
        var administrator = stale.Users.Single(u => u.Role == Role.Administrator);
        var transactions = TournamentTestTransactions.Relational(stale, out var audit,
            () => ResolveFirstAndCheckDatabase(first, database));
        var service = new TournamentService(new TournamentRepository(stale), new UserRepository(stale),
            new SkillRepository(stale), new PlayerSkillRepository(stale), new EloRuleRepository(stale), transactions, audit);
        var secondTournamentId = LoadBattle(stale, database.SecondBattleId).Tournament.Id;
        stale.SavingChanges += (_, _) =>
        {
            stale.ChangeTracker.DetectChanges();
            var user = stale.Users.Local.Single(u => u.Id == database.SharedPlayerId);
            TestContext.WriteLine($"Cancelación B antes del SQL: User.State={stale.Entry(user).State}; Elo.IsModified={stale.Entry(user).Property(u => u.Elo).IsModified}.");
        };
        ConcurrentModificationException? conflict = null;

        try
        {
            service.SetStatus(secondTournamentId, TournamentStatus.Cancelled, administrator);
        }
        catch (ConcurrentModificationException exception)
        {
            conflict = exception;
        }

        using var read = database.NewContext();
        var (firstTournament, firstBattle) = LoadBattle(read, database.FirstBattleId);
        var (secondTournament, secondBattle) = LoadBattle(read, database.SecondBattleId);
        WriteObservedState(read, database, firstBattle, secondBattle, conflict);
        AssertFirstVerdict(read, database, firstTournament, firstBattle);
        Assert.AreEqual(2, read.Rounds.Count());
        Assert.AreEqual(4, read.Battles.Count());
        Assert.AreEqual(8, read.BattleParticipants.Count());
        Assert.AreEqual(1200, read.Users.Single(u => u.Id == database.SecondRivalId).Elo);
        Assert.IsNull(secondBattle.Winner);
        Assert.IsNull(secondBattle.VerdictComment);
        Assert.IsNull(secondBattle.FinishedAt);
        Assert.IsTrue(secondBattle.Participants.All(p => p.EloBefore == 1200 && p.EloAfter == null));
        if (conflict is not null)
        {
            Assert.AreEqual(database.SecondToken, secondTournament.ConcurrencyToken);
            Assert.AreEqual(TournamentStatus.InProgress, secondTournament.Status);
            Assert.IsTrue(secondTournament.GetRounds().Single().Battles.All(b => b.Status == BattleStatus.Pending));
            Assert.IsTrue(secondTournament.Registrations.All(r => r.Status == RegistrationStatus.Accepted));
        }
        else
        {
            Assert.AreNotEqual(database.SecondToken, secondTournament.ConcurrencyToken);
            Assert.AreEqual(TournamentStatus.Cancelled, secondTournament.Status);
            Assert.IsTrue(secondTournament.GetRounds().Single().Battles.All(b => b.Status == BattleStatus.Cancelled));
            Assert.IsTrue(secondTournament.Registrations.All(r => r.Status == RegistrationStatus.Cancelled));
        }

        Assert.AreEqual(1216, read.Users.Single(u => u.Id == database.SharedPlayerId).Elo,
            "Cancelar otro torneo sin cambiar ELO sobrescribió el ELO del fallo ya confirmado.");
    }

    [TestMethod]
    public void DetachedNonEloTournamentUpdateMustNotOverwriteNewerSharedPlayerElo()
    {
        using var database = new SharedPlayerDatabase();
        using var stale = database.NewContext();
        using var first = database.NewContext();
        var repository = new TournamentRepository(stale);
        var detached = repository.GetById(database.OpenTournamentId)!;
        stale.ChangeTracker.Clear();
        detached.Name = "Nombre modificado sin tocar ELO";
        stale.SavingChanges += (_, _) =>
        {
            stale.ChangeTracker.DetectChanges();
            var user = stale.Users.Local.Single(u => u.Id == database.SharedPlayerId);
            TestContext.WriteLine($"Grafo desconectado antes del SQL: User.State={stale.Entry(user).State}; Elo.IsModified={stale.Entry(user).Property(u => u.Elo).IsModified}.");
            ResolveFirstAndCheckDatabase(first, database);
        };
        ConcurrentModificationException? conflict = null;
        try
        {
            repository.Update(detached);
        }
        catch (ConcurrentModificationException exception)
        {
            conflict = exception;
        }

        using var read = database.NewContext();
        var (firstTournament, firstBattle) = LoadBattle(read, database.FirstBattleId);
        var saved = new TournamentRepository(read).GetById(database.OpenTournamentId)!;
        TestContext.WriteLine($"Actualización desconectada: conflicto={conflict is not null}; nombre={saved.Name}; " +
            $"ELO compartido={read.Users.Single(u => u.Id == database.SharedPlayerId).Elo}; snapshot del fallo A={firstBattle.Winner?.EloAfter}.");
        AssertFirstVerdict(read, database, firstTournament, firstBattle);
        Assert.AreEqual(TournamentStatus.Open, saved.Status);
        Assert.IsEmpty(saved.GetRounds());
        Assert.HasCount(4, saved.Registrations);
        Assert.IsTrue(saved.Registrations.All(r => r.Status == RegistrationStatus.Accepted));
        Assert.AreEqual(2, read.Rounds.Count());
        Assert.AreEqual(4, read.Battles.Count());
        Assert.AreEqual(8, read.BattleParticipants.Count());
        if (conflict is not null)
        {
            Assert.AreEqual(database.OpenToken, saved.ConcurrencyToken);
            Assert.AreEqual("Copa del Aura", saved.Name);
        }
        else
        {
            Assert.AreNotEqual(database.OpenToken, saved.ConcurrencyToken);
            Assert.AreEqual("Nombre modificado sin tocar ELO", saved.Name);
        }

        Assert.AreEqual(1216, read.Users.Single(u => u.Id == database.SharedPlayerId).Elo,
            "El Update de un grafo desconectado sobrescribió ELO sin modificarlo explícitamente.");
    }

    [TestMethod]
    public void SequentialResolutionsFromFreshContextsAccumulateBothEloChanges()
    {
        using var database = new SharedPlayerDatabase();
        using (var first = database.NewContext())
        {
            ResolveFirstAndCheckDatabase(first, database);
        }

        using (var second = database.NewContext())
        {
            Battles(second).Resolve(database.SecondBattleId, database.OrganizerId, database.SharedPlayerId, "Ganó la segunda batalla.");
        }

        using var read = database.NewContext();
        var (firstTournament, firstBattle) = LoadBattle(read, database.FirstBattleId);
        var (secondTournament, secondBattle) = LoadBattle(read, database.SecondBattleId);
        WriteObservedState(read, database, firstBattle, secondBattle, null);
        AssertFirstVerdict(read, database, firstTournament, firstBattle);
        Assert.AreNotEqual(database.SecondToken, secondTournament.ConcurrencyToken);
        Assert.AreEqual(BattleStatus.Finished, secondBattle.Status);
        Assert.AreEqual(database.SharedPlayerId, secondBattle.Winner!.Registration.Player.Id);
        Assert.AreEqual(RegistrationStatus.Accepted, secondBattle.Winner.Registration.Status);
        var loser = secondBattle.Participants.Single(p => p.Registration.Player.Id == database.SecondRivalId);
        Assert.AreEqual(RegistrationStatus.Eliminated, loser.Registration.Status);
        Assert.AreEqual(1200, loser.EloBefore);
        Assert.AreEqual(1185, loser.EloAfter);
        Assert.AreEqual(1216, secondBattle.Winner.EloBefore);
        Assert.AreEqual(1231, secondBattle.Winner.EloAfter);
        Assert.AreEqual(1231, read.Users.Single(u => u.Id == database.SharedPlayerId).Elo);
        Assert.AreEqual(1185, read.Users.Single(u => u.Id == database.SecondRivalId).Elo);
    }

    [TestMethod]
    public void RejectedResolutionPreservesCommittedUserTokensAndTheRejectedTournamentVersion()
    {
        using var database = new SharedPlayerDatabase();
        using var stale = database.NewContext();
        using var first = database.NewContext();
        var rivalToken = stale.Users.Single(u => u.Id == database.SecondRivalId).ConcurrencyToken;
        Guid committedSharedToken = default;
        stale.SavingChanges += (_, _) =>
        {
            ResolveFirstAndCheckDatabase(first, database);
            using var committed = database.NewContext();
            committedSharedToken = committed.Users.Single(u => u.Id == database.SharedPlayerId).ConcurrencyToken;
        };

        Assert.ThrowsExactly<ConcurrentModificationException>(() =>
            Battles(stale).Resolve(database.SecondBattleId, database.OrganizerId, database.SharedPlayerId, "Fallo que debe rechazarse."));

        using var read = database.NewContext();
        var (tournament, battle) = LoadBattle(read, database.SecondBattleId);
        Assert.AreEqual(database.SecondToken, tournament.ConcurrencyToken);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.IsNull(battle.Winner);
        Assert.IsNull(battle.VerdictComment);
        Assert.IsNull(battle.FinishedAt);
        Assert.IsTrue(tournament.Registrations.All(r => r.Status == RegistrationStatus.Accepted));
        Assert.IsTrue(battle.Participants.All(p => p.EloBefore == 1200 && p.EloAfter == null));
        Assert.AreEqual(committedSharedToken, read.Users.Single(u => u.Id == database.SharedPlayerId).ConcurrencyToken);
        Assert.AreEqual(1216, read.Users.Single(u => u.Id == database.SharedPlayerId).Elo);
        Assert.AreEqual(rivalToken, read.Users.Single(u => u.Id == database.SecondRivalId).ConcurrencyToken);
        Assert.AreEqual(1200, read.Users.Single(u => u.Id == database.SecondRivalId).Elo);
    }

    [TestMethod]
    public void SuccessfulResolutionRenewsOnlyTheTwoParticipantUserTokens()
    {
        using var database = new SharedPlayerDatabase();
        Dictionary<int, Guid> originalTokens;
        using (var initial = database.NewContext())
        {
            originalTokens = initial.Users.ToDictionary(u => u.Id, u => u.ConcurrencyToken);
        }

        using (var context = database.NewContext())
        {
            ResolveFirstAndCheckDatabase(context, database);
        }

        using var read = database.NewContext();
        foreach (var user in read.Users)
        {
            if (user.Id == database.SharedPlayerId || user.Id == database.FirstRivalId)
            {
                Assert.AreNotEqual(originalTokens[user.Id], user.ConcurrencyToken);
            }
            else
            {
                Assert.AreEqual(originalTokens[user.Id], user.ConcurrencyToken);
            }
        }
    }

    private void ResolveFirstAndCheckDatabase(FarmeORTContext context, SharedPlayerDatabase database)
    {
        Battles(context).Resolve(database.FirstBattleId, database.OrganizerId, database.SharedPlayerId, "Ganó la primera batalla.");
        using var read = database.NewContext();
        var (firstTournament, firstBattle) = LoadBattle(read, database.FirstBattleId);
        var (secondTournament, secondBattle) = LoadBattle(read, database.SecondBattleId);
        AssertFirstVerdict(read, database, firstTournament, firstBattle);
        Assert.AreEqual(1216, read.Users.Single(u => u.Id == database.SharedPlayerId).Elo);
        Assert.AreEqual(1200, read.Users.Single(u => u.Id == database.SecondRivalId).Elo);
        Assert.AreEqual(database.SecondToken, secondTournament.ConcurrencyToken);
        Assert.AreEqual(BattleStatus.Pending, secondBattle.Status);
        Assert.IsTrue(secondTournament.Registrations.All(r => r.Status == RegistrationStatus.Accepted));
        Assert.IsTrue(secondBattle.Participants.All(p => p.EloAfter == null));
        TestContext.WriteLine("Tras el primer fallo: compartido=1216, rival A=1184, rival B=1200; A Finished, B Pending; token B intacto.");
    }

    private void WriteObservedState(FarmeORTContext read, SharedPlayerDatabase database, Battle first, Battle second,
        ConcurrentModificationException? conflict)
    {
        TestContext.WriteLine($"Conflicto detectado: {conflict is not null}; ELO compartido={read.Users.Single(u => u.Id == database.SharedPlayerId).Elo}, " +
            $"rival A={read.Users.Single(u => u.Id == database.FirstRivalId).Elo}, rival B={read.Users.Single(u => u.Id == database.SecondRivalId).Elo}.");
        foreach (var battle in new[] { first, second })
        {
            TestContext.WriteLine($"Batalla {battle.Id}: {battle.Status}; ganador={battle.Winner?.Registration.Player.Id}; comentario={battle.VerdictComment}; fecha={battle.FinishedAt:O}.");
            foreach (var participant in battle.Participants)
            {
                TestContext.WriteLine($"Jugador {participant.Registration.Player.Id}: inscripción={participant.Registration.Status}; " +
                    $"EloBefore={participant.EloBefore}; EloAfter={participant.EloAfter}.");
            }
        }
    }

    private static void AssertFirstVerdict(FarmeORTContext read, SharedPlayerDatabase database, Tournament tournament, Battle battle)
    {
        Assert.AreNotEqual(database.FirstToken, tournament.ConcurrencyToken);
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.AreEqual(BattleStatus.Finished, battle.Status);
        Assert.AreEqual(database.SharedPlayerId, battle.Winner!.Registration.Player.Id);
        Assert.AreEqual("Ganó la primera batalla.", battle.VerdictComment);
        Assert.IsNotNull(battle.FinishedAt);
        Assert.AreEqual(RegistrationStatus.Accepted, battle.Winner.Registration.Status);
        Assert.AreEqual(1200, battle.Winner.EloBefore);
        Assert.AreEqual(1216, battle.Winner.EloAfter);
        var loser = battle.Participants.Single(p => p.Registration.Player.Id == database.FirstRivalId);
        Assert.AreEqual(RegistrationStatus.Eliminated, loser.Registration.Status);
        Assert.AreEqual(1200, loser.EloBefore);
        Assert.AreEqual(1184, loser.EloAfter);
        Assert.AreEqual(1184, read.Users.Single(u => u.Id == database.FirstRivalId).Elo);
    }

    private static BattleService Battles(FarmeORTContext context) =>
        new(new TournamentRepository(context), new PlayerSkillRepository(context), new StandardEloCalculator());

    private static (Tournament Tournament, Battle Battle) LoadBattle(FarmeORTContext context, int battleId)
    {
        var tournament = new TournamentRepository(context).GetByBattleId(battleId)!;
        return (tournament, tournament.GetRounds().Single().Battles.Single(b => b.Id == battleId));
    }

    private sealed class SharedPlayerDatabase : IDisposable
    {
        private readonly SqliteConnection connection = new("Data Source=:memory:");

        public SharedPlayerDatabase()
        {
            connection.Open();
            using var seed = NewContext();
            seed.Database.EnsureCreated();
            var organizer = CreateUser("Organizer", Role.Organizer);
            var administrator = CreateUser("Administrator", Role.Administrator);
            var shared = CreateUser("SharedPlayer", Role.Player);
            var others = Enumerable.Range(0, 6).Select(i => CreateUser($"Player{i}", Role.Player)).ToArray();
            seed.AddRange(organizer, administrator, shared);
            seed.AddRange(others);
            seed.SaveChanges();
            var first = CreateTournament(seed, organizer.Id, "FIRST2026", [shared, .. others.Take(3)]);
            var second = CreateTournament(seed, organizer.Id, "SECOND2026", [shared, .. others.Skip(3)]);
            var open = new Tournament
            {
                Code = "OPEN2026",
                Name = "Copa del Aura",
                Description = "Torneo abierto para diagnosticar grafos desconectados.",
                Capacity = 4,
                OrganizerId = organizer.Id,
                EloRuleId = 1,
            };
            var today = DateOnly.FromDateTime(DateTime.Today);
            open.SetDates(today, today.AddDays(7));
            foreach (var player in new[] { shared }.Concat(others.Skip(3)))
            {
                open.Register(player, []);
            }

            new TournamentRepository(seed).Add(open);
            OpenTournamentId = open.Id;
            OpenToken = open.ConcurrencyToken;
            OrganizerId = organizer.Id;
            SharedPlayerId = shared.Id;
            FirstRivalId = others[0].Id;
            SecondRivalId = others[3].Id;
            FirstBattleId = first.GetRounds().Single().Battles.First().Id;
            SecondBattleId = second.GetRounds().Single().Battles.First().Id;
            FirstToken = first.ConcurrencyToken;
            SecondToken = second.ConcurrencyToken;
        }

        public int OrganizerId { get; }
        public int OpenTournamentId { get; }
        public Guid OpenToken { get; }
        public int SharedPlayerId { get; }
        public int FirstRivalId { get; }
        public int SecondRivalId { get; }
        public int FirstBattleId { get; }
        public int SecondBattleId { get; }
        public Guid FirstToken { get; }
        public Guid SecondToken { get; }

        public FarmeORTContext NewContext() =>
            new(new DbContextOptionsBuilder<FarmeORTContext>().UseSqlite(connection).Options);

        public void Dispose() => connection.Dispose();

        private static Tournament CreateTournament(FarmeORTContext context, int organizerId, string code, User[] players)
        {
            var tournament = new Tournament
            {
                Code = code,
                Name = "Copa del Aura",
                Description = "Torneo para diagnosticar ELO entre torneos.",
                Capacity = 4,
                OrganizerId = organizerId,
                EloRuleId = 1,
            };
            var today = DateOnly.FromDateTime(DateTime.Today);
            tournament.SetDates(today, today.AddDays(7));
            foreach (var player in players)
            {
                tournament.Register(player, []);
            }

            var repository = new TournamentRepository(context);
            repository.Add(tournament);
            var registrations = tournament.Registrations;
            tournament.Start([
                new Battle(registrations[0], registrations[1], firstPlaysFirst: true),
                new Battle(registrations[2], registrations[3], firstPlaysFirst: true),
            ]);
            repository.Update(tournament);
            return tournament;
        }

        private static User CreateUser(string nickname, Role role) =>
            new("Ana", "Prueba", $"{nickname}@example.com", nickname, "TestPassword#123",
                new DateTime(1995, 5, 10), role);
    }
}