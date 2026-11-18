using FarmeORT.DataAccess;
using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class RoundGenerationPersistenceTests
{
    [TestMethod]
    [DataRow("create")]
    [DataRow("update")]
    [DataRow("cancel")]
    [DataRow("finish")]
    [DataRow("start")]
    public void FailedAuditInsertRollsBackSavedTournamentAndAggregate(string operation)
    {
        using var database = new RoundDatabase();
        using (var setup = database.NewContext())
        {
            var organizer = setup.Users.Single(u => u.Id == database.OrganizerId);
            if (operation is "cancel" or "finish")
            {
                var first = Rounds(setup).Generate(database.TournamentId, organizer);
                if (operation == "finish")
                {
                    ResolveRound(setup, first, organizer.Id);
                    var final = Rounds(setup).Generate(database.TournamentId, organizer);
                    ResolveRound(setup, final, organizer.Id);
                }
            }

            setup.EloRules.Add(new EloRule { Name = "Competitiva", KFactor = 48 });
            setup.SaveChanges();
        }

        string before;
        using (var read = database.NewContext())
        {
            before = Snapshot(read, database.TournamentId);
        }

        using var context = database.NewContext();
        context.Database.ExecuteSqlRaw("""
            CREATE TRIGGER RejectTournamentAudit BEFORE INSERT ON AuditLogs
            BEGIN SELECT RAISE(ABORT, 'Tournament audit rejected'); END;
            """);
        var admin = context.Users.Single(u => u.Role == Role.Administrator);
        var owner = context.Users.Single(u => u.Id == database.OrganizerId);
        var changes = RoundDatabase.NewTournament(owner.Id);
        changes.Code = "AUDIT113B";
        changes.Name = "Copa actualizada";
        changes.Capacity = 8;
        changes.EloRuleId = context.EloRules.Single(r => r.Name == "Competitiva").Id;
        var businessSaveObserved = false;

        context.SavingChanges += (_, _) =>
        {
            if (!context.ChangeTracker.Entries<AuditLog>().Any(e => e.State == EntityState.Added))
            {
                return;
            }

            Assert.IsNotNull(context.Database.CurrentTransaction);
            // Estas consultas SQL ven el guardado previo dentro de la transacción, no entidades rastreadas.
            var saved = context.Tournaments.AsNoTracking().Single(t => t.Id == database.TournamentId);
            switch (operation)
            {
                case "create":
                    Assert.IsTrue(context.Tournaments.Any(t => t.Code == changes.Code && t.Id != database.TournamentId));
                    break;
                case "update":
                    Assert.AreEqual(changes.Name, saved.Name);
                    Assert.AreEqual(changes.Capacity, saved.Capacity);
                    Assert.AreEqual(changes.EloRuleId, saved.EloRuleId);
                    break;
                case "cancel":
                    Assert.AreEqual(TournamentStatus.Cancelled, saved.Status);
                    Assert.AreEqual(4, context.Registrations.Count(r => r.Status == RegistrationStatus.Cancelled));
                    Assert.AreEqual(2, context.Battles.Count(b => b.Status == BattleStatus.Cancelled));
                    break;
                case "finish":
                    Assert.AreEqual(TournamentStatus.Finished, saved.Status);
                    Assert.AreEqual(database.PlayerIds[0], saved.ChampionId);
                    break;
                case "start":
                    Assert.AreEqual(TournamentStatus.InProgress, saved.Status);
                    Assert.AreEqual(1, context.Rounds.Count());
                    Assert.AreEqual(2, context.Battles.Count());
                    Assert.AreEqual(4, context.BattleParticipants.Count());
                    break;
            }

            businessSaveObserved = true;
        };

        var failure = Assert.ThrowsExactly<DbUpdateException>(() =>
        {
            switch (operation)
            {
                case "create": Tournaments(context).Create(changes, admin); break;
                case "update": Tournaments(context).Update(database.TournamentId, changes, admin); break;
                case "cancel": Tournaments(context).SetStatus(database.TournamentId, TournamentStatus.Cancelled, admin); break;
                case "finish": Tournaments(context).SetStatus(database.TournamentId, TournamentStatus.Finished, owner); break;
                case "start": Rounds(context).Generate(database.TournamentId, owner); break;
            }
        });

        StringAssert.Contains(failure.InnerException!.Message, "Tournament audit rejected");
        Assert.IsTrue(businessSaveObserved);
        Assert.IsNull(context.Database.CurrentTransaction);
        Assert.IsEmpty(context.ChangeTracker.Entries());
        using var verification = database.NewContext();
        Assert.AreEqual(before, Snapshot(verification, database.TournamentId));
    }

    private static string Snapshot(FarmeORTContext context, int id)
    {
        var tournament = new TournamentRepository(context).GetById(id)!;
        return System.Text.Json.JsonSerializer.Serialize(new
        {
            TournamentIds = context.Tournaments.OrderBy(t => t.Id).Select(t => t.Id).ToArray(),
            tournament.Code,
            tournament.Name,
            tournament.Description,
            tournament.Capacity,
            tournament.OrganizerId,
            tournament.EloRuleId,
            tournament.StartDate,
            tournament.EndDate,
            tournament.Status,
            tournament.ChampionId,
            tournament.ConcurrencyToken,
            Registrations = tournament.Registrations.OrderBy(r => r.Id).Select(r => new { r.Id, r.Status, PlayerId = r.Player.Id, r.Player.Elo }).ToArray(),
            Rounds = tournament.GetRounds().OrderBy(r => r.Number).Select(r => new
            {
                r.Id,
                r.Number,
                Battles = r.Battles.OrderBy(b => b.Id).Select(b => new
                {
                    b.Id,
                    b.Status,
                    b.FinishedAt,
                    b.VerdictComment,
                    WinnerId = b.Winner?.Registration.Id,
                    Participants = b.Participants.OrderBy(p => p.Registration.Id).Select(p => new
                    {
                        RegistrationId = p.Registration.Id,
                        p.EloBefore,
                        p.EloAfter,
                        p.PlaysFirst,
                    }).ToArray(),
                }).ToArray(),
            }).ToArray(),
            RoundCount = context.Rounds.Count(),
            BattleCount = context.Battles.Count(),
            ParticipantCount = context.BattleParticipants.Count(),
            Audits = context.AuditLogs.OrderBy(a => a.Id).ToArray(),
        });
    }

    [TestMethod]
    public void FirstRoundAuditsStartWithAuthenticatedOrganizer()
    {
        using var database = new RoundDatabase();
        using var context = database.NewContext();
        var runner = new TransactionRunner(context, Microsoft.Extensions.Logging.Abstractions.NullLogger<TransactionRunner>.Instance);
        var logger = new AuditLogger(new AuditLogRepository(context), TimeProvider.System, runner);
        var service = new RoundService(new TournamentRepository(context), new EloPairingStrategy(),
            new BattleFactory(new FirstChoice()), runner, logger);
        var actor = context.Users.Single(u => u.Id == database.OrganizerId);

        var round = service.Generate(database.TournamentId, actor);

        Assert.AreEqual(1, round.Number);
        using var read = database.NewContext();
        var log = read.AuditLogs.SingleOrDefault();
        Assert.IsNotNull(log);
        Assert.AreEqual(database.TournamentId, log.EntityId);
        Assert.AreEqual(database.OrganizerId, log.ResponsibleUserId);
        Assert.AreEqual("Se cambió el estado del torneo: Abierto → En curso.", log.Description);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void CompetingGenerationsPersistOnlyTheWinningRoundAndItsBattles(bool nextRound)
    {
        using var database = new RoundDatabase(nextRound);
        using var stale = database.NewContext();
        using var winner = database.NewContext();
        Round? winningRound = null;
        Guid winningToken = default;
        Action compete = () =>
        {
            winningRound = Rounds(winner).Generate(database.TournamentId, winner.Users.Single(u => u.Id == database.OrganizerId));
            winningToken = new TournamentRepository(winner).GetById(database.TournamentId)!.ConcurrencyToken;
        };

        Assert.ThrowsExactly<ConcurrentModificationException>(() =>
            Rounds(stale, compete).Generate(database.TournamentId, stale.Users.Single(u => u.Id == database.OrganizerId)));

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(database.TournamentId)!;
        Assert.IsNotNull(winningRound);
        Assert.AreEqual(winningToken, saved.ConcurrencyToken);
        Assert.AreEqual(1, read.AuditLogs.Count());
        Assert.AreEqual(TournamentStatus.InProgress, saved.Status);
        AssertBracket(read, saved, database, nextRound ? 2 : 1);
        var latest = saved.GetRounds().Single(r => r.Number == (nextRound ? 2 : 1));
        Assert.AreEqual(winningRound.Id, latest.Id);
        CollectionAssert.AreEquivalent(winningRound.Battles.Select(b => b.Id).ToArray(), latest.Battles.Select(b => b.Id).ToArray());
        Assert.IsTrue(latest.Battles.All(b => b.Status == BattleStatus.Pending && b.Winner == null));
        Assert.IsTrue(latest.Battles.SelectMany(b => b.Participants).All(p =>
            p.Registration.Status == RegistrationStatus.Accepted && p.EloBefore == p.Registration.Player.Elo && p.EloAfter == null));
        AssertUnchangedElos(read, database);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void StaleGenerationCannotRestoreACancelledTournamentOrLeavePartialChildren(bool nextRound)
    {
        using var database = new RoundDatabase(nextRound);
        using var stale = database.NewContext();
        using var cancellation = database.NewContext();
        Guid winningToken = default;
        Action compete = () =>
        {
            var admin = cancellation.Users.Single(u => u.Role == Role.Administrator);
            winningToken = Tournaments(cancellation).SetStatus(database.TournamentId, TournamentStatus.Cancelled, admin).ConcurrencyToken;
        };

        Assert.ThrowsExactly<ConcurrentModificationException>(() =>
            Rounds(stale, compete).Generate(database.TournamentId, stale.Users.Single(u => u.Id == database.OrganizerId)));

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(database.TournamentId)!;
        Assert.AreEqual(winningToken, saved.ConcurrencyToken);
        Assert.AreEqual(TournamentStatus.Cancelled, saved.Status);
        AssertBracket(read, saved, database, nextRound ? 1 : 0);
        Assert.IsFalse(saved.HasUnresolvedBattles);
        Assert.IsTrue(saved.GetRounds().SelectMany(r => r.Battles).All(b => b.Status == BattleStatus.Finished));
        foreach (var registration in saved.Registrations)
        {
            var wasAccepted = !nextRound || database.PlayerIds.Take(2).Contains(registration.Player.Id);
            Assert.AreEqual(wasAccepted ? RegistrationStatus.Cancelled : RegistrationStatus.Eliminated, registration.Status);
        }

        AssertUnchangedElos(read, database);
    }

    [TestMethod]
    public void StaleFirstRoundCannotUndoACompetingRegistrationCancellation()
    {
        using var database = new RoundDatabase();
        using var stale = database.NewContext();
        using var cancellation = database.NewContext();
        var playerId = database.PlayerIds.Last();
        Guid winningToken = default;
        Action compete = () =>
        {
            var repository = new TournamentRepository(cancellation);
            var tournament = repository.GetById(database.TournamentId)!;
            var registration = tournament.Registrations.Single(r => r.Player.Id == playerId);
            var service = new RegistrationService(repository, new PlayerSkillRepository(cancellation), TimeProvider.System);
            service.SetStatus(database.TournamentId, registration.Id, RegistrationStatus.Cancelled, registration.Player);
            winningToken = tournament.ConcurrencyToken;
        };

        Assert.ThrowsExactly<ConcurrentModificationException>(() =>
            Rounds(stale, compete).Generate(database.TournamentId, stale.Users.Single(u => u.Id == database.OrganizerId)));

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(database.TournamentId)!;
        AssertBracket(read, saved, database, 0);
        Assert.AreEqual(winningToken, saved.ConcurrencyToken);
        Assert.AreEqual(TournamentStatus.Open, saved.Status);
        Assert.AreEqual(RegistrationStatus.Cancelled, saved.Registrations.Single(r => r.Player.Id == playerId).Status);
        Assert.AreEqual(3, saved.Registrations.Count(r => r.Status == RegistrationStatus.Accepted));
        AssertUnchangedElos(read, database);
    }

    [TestMethod]
    public void StaleFirstRoundCannotOverwriteAnIncreasedCapacity()
    {
        using var database = new RoundDatabase();
        using var stale = database.NewContext();
        using var modification = database.NewContext();
        Guid winningToken = default;
        Action compete = () =>
        {
            var changes = RoundDatabase.NewTournament(database.OrganizerId);
            changes.Capacity = 8;
            changes.Name = "Copa de cupo ampliado";
            winningToken = Tournaments(modification).Update(database.TournamentId, changes, modification.Users.Single(u => u.Role == Role.Administrator)).ConcurrencyToken;
        };

        Assert.ThrowsExactly<ConcurrentModificationException>(() =>
            Rounds(stale, compete).Generate(database.TournamentId, stale.Users.Single(u => u.Id == database.OrganizerId)));

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(database.TournamentId)!;
        AssertBracket(read, saved, database, 0);
        Assert.AreEqual(winningToken, saved.ConcurrencyToken);
        Assert.AreEqual(TournamentStatus.Open, saved.Status);
        Assert.AreEqual(8, saved.Capacity);
        Assert.AreEqual("Copa de cupo ampliado", saved.Name);
        Assert.IsFalse(saved.IsFull);
        Assert.IsTrue(saved.Registrations.All(r => r.Status == RegistrationStatus.Accepted));
        AssertUnchangedElos(read, database);
    }

    [TestMethod]
    public void StaleNextRoundCannotRestoreInProgressAfterACompetingFinalAndCompletion()
    {
        using var database = new RoundDatabase(nextRound: true);
        using var stale = database.NewContext();
        using var completion = database.NewContext();
        Guid winningToken = default;
        Action compete = () =>
        {
            var final = Rounds(completion).Generate(database.TournamentId, completion.Users.Single(u => u.Id == database.OrganizerId));
            ResolveRound(completion, final, database.OrganizerId);
            var organizer = completion.Users.Single(u => u.Id == database.OrganizerId);
            winningToken = Tournaments(completion).SetStatus(database.TournamentId, TournamentStatus.Finished, organizer).ConcurrencyToken;
        };

        Assert.ThrowsExactly<ConcurrentModificationException>(() =>
            Rounds(stale, compete).Generate(database.TournamentId, stale.Users.Single(u => u.Id == database.OrganizerId)));

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(database.TournamentId)!;
        Assert.AreEqual(winningToken, saved.ConcurrencyToken);
        AssertCompletedTournament(read, saved, database);
    }

    [TestMethod]
    public void SuccessfulRoundsPairSurvivorsAndPersistTournamentCompletion()
    {
        using var database = new RoundDatabase();
        for (var i = 0; i < 2; i++)
        {
            using var context = database.NewContext();
            var round = Rounds(context).Generate(database.TournamentId, context.Users.Single(u => u.Id == database.OrganizerId));
            Assert.AreEqual(i + 1, round.Number);
            ResolveRound(context, round, database.OrganizerId);
        }

        using (var context = database.NewContext())
        {
            var organizer = context.Users.Single(u => u.Id == database.OrganizerId);
            Tournaments(context).SetStatus(database.TournamentId, TournamentStatus.Finished, organizer);
        }

        using var read = database.NewContext();
        AssertCompletedTournament(read, new TournamentRepository(read).GetById(database.TournamentId)!, database);
        var logs = read.AuditLogs.OrderBy(a => a.Id).ToArray();
        CollectionAssert.AreEqual(new[]
        {
            "Se cambió el estado del torneo: Abierto → En curso.",
            "Se cambió el estado del torneo: En curso → Finalizado.",
        }, logs.Select(a => a.Description).ToArray());
        Assert.IsTrue(logs.All(a => a.ResponsibleUserId == database.OrganizerId));
    }

    private static RoundService Rounds(FarmeORTContext context, Action? beforeBegin = null)
    {
        var runner = TournamentTestTransactions.Relational(context, out var audit, beforeBegin);
        return new RoundService(new TournamentRepository(context), new EloPairingStrategy(), new BattleFactory(new FirstChoice()), runner, audit);
    }

    private static TournamentService Tournaments(FarmeORTContext context)
    {
        var runner = TournamentTestTransactions.Relational(context, out var audit);
        return new TournamentService(new TournamentRepository(context), new UserRepository(context), new SkillRepository(context),
            new PlayerSkillRepository(context), new EloRuleRepository(context), runner, audit);
    }

    private static void ResolveRound(FarmeORTContext context, Round round, int organizerId)
    {
        var service = new BattleService(new TournamentRepository(context), new PlayerSkillRepository(context), new StandardEloCalculator());
        foreach (var battle in round.Battles)
        {
            var winnerId = battle.Participants.Min(p => p.Registration.Player.Id);
            service.Resolve(battle.Id, organizerId, winnerId, "Ganó por una mejor demostración de aura.");
        }
    }

    private static void AssertBracket(FarmeORTContext read, Tournament saved, RoundDatabase database, int roundCount)
    {
        Assert.HasCount(roundCount, saved.GetRounds());
        Assert.AreEqual(roundCount, read.Rounds.Count());
        var battleCount = roundCount == 0 ? 0 : roundCount + 1;
        Assert.AreEqual(battleCount, read.Battles.Count());
        Assert.AreEqual(battleCount * 2, read.BattleParticipants.Count());
        Assert.AreEqual(0, read.BattleTurns.Count());
        Assert.HasCount(4, read.Registrations.ToList());
        CollectionAssert.AreEqual(Enumerable.Range(1, roundCount).ToArray(), saved.GetRounds().Select(r => r.Number).Order().ToArray());
        foreach (var round in saved.GetRounds())
        {
            var playerIds = round.Battles.SelectMany(b => b.Participants).Select(p => p.Registration.Player.Id).ToArray();
            Assert.AreEqual(playerIds.Length, playerIds.Distinct().Count());
            Assert.IsTrue(round.Battles.All(b => b.Participants.Count == 2 && b.Participants.Count(p => p.PlaysFirst) == 1));
            Assert.IsTrue(round.Battles.SelectMany(b => b.Participants).All(p => saved.Registrations.Contains(p.Registration)));
            var expectedPairs = round.Number == 1
                ? new[] { $"{database.PlayerIds[0]}:{database.PlayerIds[3]}", $"{database.PlayerIds[1]}:{database.PlayerIds[2]}" }
                : [$"{database.PlayerIds[0]}:{database.PlayerIds[1]}"];
            var actualPairs = round.Battles.Select(b => string.Join(":", b.Participants.Select(p => p.Registration.Player.Id).Order())).ToArray();
            CollectionAssert.AreEquivalent(expectedPairs, actualPairs);
        }

        var unresolvedPlayers = saved.GetRounds().SelectMany(r => r.Battles)
            .Where(b => b.Status is BattleStatus.Pending or BattleStatus.InArbitration)
            .SelectMany(b => b.Participants).Select(p => p.Registration.Player.Id).ToArray();
        Assert.AreEqual(unresolvedPlayers.Length, unresolvedPlayers.Distinct().Count());
    }

    private static void AssertCompletedTournament(FarmeORTContext read, Tournament saved, RoundDatabase database)
    {
        AssertBracket(read, saved, database, 2);
        Assert.AreEqual(TournamentStatus.Finished, saved.Status);
        Assert.AreEqual(database.PlayerIds[0], saved.ChampionId);
        Assert.IsFalse(saved.HasUnresolvedBattles);
        Assert.IsTrue(saved.GetRounds().SelectMany(r => r.Battles).All(b =>
            b.Status == BattleStatus.Finished && b.Winner != null && b.FinishedAt != null && b.VerdictComment != null));
        Assert.AreEqual(database.PlayerIds[0], saved.Registrations.Single(r => r.Status == RegistrationStatus.Accepted).Player.Id);
        Assert.AreEqual(3, saved.Registrations.Count(r => r.Status == RegistrationStatus.Eliminated));
        var final = saved.GetRounds().Single(r => r.Number == 2).Battles.Single();
        Assert.AreEqual(database.PlayerIds[0], final.Winner!.Registration.Player.Id);
        Assert.AreEqual(1216, final.Winner.EloBefore);
        Assert.AreEqual(1232, final.Winner.EloAfter);
        Assert.AreEqual(1232, read.Users.Single(u => u.Id == database.PlayerIds[0]).Elo);
        Assert.AreEqual(1200, read.Users.Single(u => u.Id == database.PlayerIds[1]).Elo);
        Assert.AreEqual(1184, read.Users.Single(u => u.Id == database.PlayerIds[2]).Elo);
        Assert.AreEqual(1184, read.Users.Single(u => u.Id == database.PlayerIds[3]).Elo);
    }

    private static void AssertUnchangedElos(FarmeORTContext read, RoundDatabase database)
    {
        foreach (var (id, elo) in database.InitialElos)
        {
            Assert.AreEqual(elo, read.Users.Single(u => u.Id == id).Elo);
        }
    }

    private sealed class FirstChoice : IRandomChoice
    {
        public bool ChooseFirst() => true;
    }

    private sealed class RoundDatabase : IDisposable
    {
        private readonly SqliteConnection connection = new("Data Source=:memory:");

        public RoundDatabase(bool nextRound = false)
        {
            connection.Open();
            using var seed = NewContext();
            seed.Database.EnsureCreated();
            var organizer = CreateUser("Organizer", Role.Organizer);
            seed.AddRange(organizer, CreateUser("Administrator", Role.Administrator));
            var players = Enumerable.Range(0, 4).Select(i => CreateUser($"Player{i}", Role.Player)).ToArray();
            seed.AddRange(players);
            seed.SaveChanges();
            var tournament = NewTournament(organizer.Id);
            foreach (var player in players)
            {
                tournament.Register(player, []);
            }

            new TournamentRepository(seed).Add(tournament);
            TournamentId = tournament.Id;
            OrganizerId = organizer.Id;
            PlayerIds = players.Select(p => p.Id).ToArray();
            if (nextRound)
            {
                ResolveRound(seed, Rounds(seed).Generate(TournamentId, seed.Users.Single(u => u.Id == OrganizerId)), OrganizerId);
            }

            InitialElos = players.ToDictionary(p => p.Id, p => p.Elo);
        }

        public int TournamentId { get; }
        public int OrganizerId { get; }
        public int[] PlayerIds { get; }
        public Dictionary<int, int> InitialElos { get; }

        public static Tournament NewTournament(int organizerId)
        {
            var tournament = new Tournament
            {
                Code = "AURA2026",
                Name = "Copa del Aura",
                Description = "Torneo para verificar rondas concurrentes.",
                Capacity = 4,
                OrganizerId = organizerId,
                EloRuleId = 1,
            };
            var today = DateOnly.FromDateTime(DateTime.Today);
            tournament.SetDates(today, today.AddDays(7));
            return tournament;
        }

        public FarmeORTContext NewContext() =>
            new(new DbContextOptionsBuilder<FarmeORTContext>().UseSqlite(connection).Options);

        public void Dispose() => connection.Dispose();

        private static User CreateUser(string nickname, Role role) =>
            new("Ana", "Prueba", $"{nickname}@example.com", nickname, "TestPassword#123",
                new DateTime(1995, 5, 10), role);
    }
}