using FarmeORT.DataAccess;
using FarmeORT.Domain;
using FarmeORT.Exceptions;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class BattleTurnPersistenceTests
{
    [TestMethod]
    [DataRow(0, false)]
    [DataRow(0, true)]
    [DataRow(7, false)]
    [DataRow(7, true)]
    public void CompetingSubmissionsPersistOnlyTheWinningTurn(int earlierTurns, bool differentSkill)
    {
        using var database = new TurnDatabase(earlierTurns);
        using var staleContext = database.NewContext();
        using var winningContext = database.NewContext();
        var winningService = Service(winningContext);
        var playerId = earlierTurns % 2 == 0 ? database.FirstPlayerId : database.SecondPlayerId;
        var skillId = database.SkillIds[earlierTurns / 2];
        var staleSkillId = database.SkillIds[(earlierTurns / 2) + (differentSkill ? 1 : 0)];
        Guid winningToken = default;
        // SavingChanges ocurre antes del SQL: el rival guarda después de validar/agregar el turno obsoleto.
        staleContext.SavingChanges += (_, _) =>
        {
            winningService.CastSkill(database.BattleId, playerId, skillId);
            winningToken = new TournamentRepository(winningContext).GetByBattleId(database.BattleId)!.ConcurrencyToken;
        };

        Assert.ThrowsExactly<ConcurrentModificationException>(() =>
            Service(staleContext).CastSkill(database.BattleId, playerId, staleSkillId));

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetByBattleId(database.BattleId)!;
        Assert.AreEqual(winningToken, saved.ConcurrencyToken);
        Assert.AreEqual(TournamentStatus.InProgress, saved.Status);
        var battle = BattleOf(saved, database.BattleId);
        AssertTurns(read, battle, earlierTurns + 1);
        Assert.AreEqual(playerId, battle.Turns.Last().Player.Id);
        Assert.AreEqual(skillId, battle.Turns.Last().Skill.Id);
        Assert.AreEqual(earlierTurns == 7 ? BattleStatus.InArbitration : BattleStatus.Pending, battle.Status);
        if (earlierTurns == 0)
        {
            Assert.AreEqual(database.SecondPlayerId, battle.CurrentParticipant.Registration.Player.Id);
        }

        Assert.IsNull(battle.Winner);
        Assert.IsNull(battle.VerdictComment);
        Assert.IsNull(battle.FinishedAt);
        Assert.IsTrue(saved.Registrations.All(r => r.Status == RegistrationStatus.Accepted && r.Player.Elo == User.InitialElo));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(7)]
    public void StaleTurnCannotOverwriteACompetingVerdictOrItsElo(int earlierTurns)
    {
        using var database = new TurnDatabase(earlierTurns);
        using var staleContext = database.NewContext();
        using var verdictContext = database.NewContext();
        const string comment = "Ganó por una mejor demostración de aura.";
        Guid winningToken = default;
        DateTime? finishedAt = null;
        staleContext.SavingChanges += (_, _) =>
        {
            var verdict = Service(verdictContext).Resolve(database.BattleId, database.OrganizerId, database.FirstPlayerId, comment);
            finishedAt = verdict.FinishedAt;
            winningToken = new TournamentRepository(verdictContext).GetByBattleId(database.BattleId)!.ConcurrencyToken;
        };
        var playerId = earlierTurns % 2 == 0 ? database.FirstPlayerId : database.SecondPlayerId;

        Assert.ThrowsExactly<ConcurrentModificationException>(() =>
            Service(staleContext).CastSkill(database.BattleId, playerId, database.SkillIds[earlierTurns / 2]));

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetByBattleId(database.BattleId)!;
        Assert.AreEqual(winningToken, saved.ConcurrencyToken);
        Assert.AreEqual(TournamentStatus.InProgress, saved.Status);
        var battle = BattleOf(saved, database.BattleId);
        AssertTurns(read, battle, earlierTurns);
        Assert.AreEqual(BattleStatus.Finished, battle.Status);
        Assert.AreEqual(comment, battle.VerdictComment);
        Assert.IsNotNull(finishedAt);
        Assert.AreEqual(finishedAt, battle.FinishedAt);
        Assert.AreEqual(database.FirstPlayerId, battle.Winner!.Registration.Player.Id);
        var winner = battle.Winner;
        var loser = battle.Participants.Single(p => p != winner);
        Assert.AreEqual(RegistrationStatus.Accepted, winner.Registration.Status);
        Assert.AreEqual(RegistrationStatus.Eliminated, loser.Registration.Status);
        Assert.AreEqual(User.InitialElo, winner.EloBefore);
        Assert.AreEqual(User.InitialElo, loser.EloBefore);
        Assert.AreEqual(1216, winner.EloAfter);
        Assert.AreEqual(1184, loser.EloAfter);
        Assert.AreEqual(1216, read.Users.Single(u => u.Id == database.FirstPlayerId).Elo);
        Assert.AreEqual(1184, read.Users.Single(u => u.Id == database.SecondPlayerId).Elo);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(7)]
    public void StaleTurnCannotRestoreACancelledTournamentOrBattle(int earlierTurns)
    {
        using var database = new TurnDatabase(earlierTurns);
        using var staleContext = database.NewContext();
        using var cancellationContext = database.NewContext();
        Guid winningToken = default;
        staleContext.SavingChanges += (_, _) =>
        {
            var transactions = TournamentTestTransactions.Relational(cancellationContext, out var audit);
            var tournaments = new TournamentService(new TournamentRepository(cancellationContext),
                new UserRepository(cancellationContext), new SkillRepository(cancellationContext),
                new PlayerSkillRepository(cancellationContext), new EloRuleRepository(cancellationContext), transactions, audit);
            var administrator = cancellationContext.Users.Single(u => u.Role == Role.Administrator);
            winningToken = tournaments.SetStatus(database.TournamentId, TournamentStatus.Cancelled, administrator).ConcurrencyToken;
        };
        var playerId = earlierTurns % 2 == 0 ? database.FirstPlayerId : database.SecondPlayerId;

        Assert.ThrowsExactly<ConcurrentModificationException>(() =>
            Service(staleContext).CastSkill(database.BattleId, playerId, database.SkillIds[earlierTurns / 2]));

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetByBattleId(database.BattleId)!;
        Assert.AreEqual(winningToken, saved.ConcurrencyToken);
        Assert.AreEqual(TournamentStatus.Cancelled, saved.Status);
        var battle = BattleOf(saved, database.BattleId);
        AssertTurns(read, battle, earlierTurns);
        Assert.IsTrue(saved.GetRounds().Single().Battles.All(b => b.Status == BattleStatus.Cancelled));
        Assert.IsTrue(saved.Registrations.All(r => r.Status == RegistrationStatus.Cancelled && r.Player.Elo == User.InitialElo));
        Assert.IsNull(battle.Winner);
        Assert.IsNull(battle.VerdictComment);
        Assert.IsNull(battle.FinishedAt);
        Assert.IsTrue(battle.Participants.All(p => p.EloBefore == User.InitialElo && p.EloAfter == null));
    }

    [TestMethod]
    public void PersistedTurnsPreserveParticipationAlternationAndSkillUniquenessRules()
    {
        using var database = new TurnDatabase();
        using (var context = database.NewContext())
        {
            var service = Service(context);
            Assert.ThrowsExactly<NotYourTurnException>(() =>
                service.CastSkill(database.BattleId, database.SecondPlayerId, database.SkillIds[0]));
            var outsider = context.Users.Single(u => u.Nickname == "Player2");
            Assert.ThrowsExactly<NotBattleParticipantException>(() =>
                service.CastSkill(database.BattleId, outsider.Id, database.SkillIds[0]));
            service.CastSkill(database.BattleId, database.FirstPlayerId, database.SkillIds[0]);
        }

        using (var context = database.NewContext())
        {
            Service(context).CastSkill(database.BattleId, database.SecondPlayerId, database.SkillIds[0]);
        }

        using (var context = database.NewContext())
        {
            var service = Service(context);
            Assert.ThrowsExactly<SkillAlreadyUsedInBattleException>(() =>
                service.CastSkill(database.BattleId, database.FirstPlayerId, database.SkillIds[0]));
            service.CastSkill(database.BattleId, database.FirstPlayerId, database.SkillIds[1]);
        }

        using var read = database.NewContext();
        var battle = BattleOf(new TournamentRepository(read).GetByBattleId(database.BattleId)!, database.BattleId);
        AssertTurns(read, battle, 3);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        CollectionAssert.AreEqual(new[] { database.FirstPlayerId, database.SecondPlayerId, database.FirstPlayerId },
            battle.Turns.Select(t => t.Player.Id).ToArray());
        CollectionAssert.AreEqual(new[] { database.SkillIds[0], database.SkillIds[0], database.SkillIds[1] },
            battle.Turns.Select(t => t.Skill.Id).ToArray());
        Assert.AreEqual(database.SecondPlayerId, battle.CurrentParticipant.Registration.Player.Id);
    }

    [TestMethod]
    public void EightSuccessfulServiceSubmissionsPersistInOrderAndEnterArbitration()
    {
        using var database = new TurnDatabase();
        for (var i = 0; i < 8; i++)
        {
            using var context = database.NewContext();
            var playerId = i % 2 == 0 ? database.FirstPlayerId : database.SecondPlayerId;
            var battle = Service(context).CastSkill(database.BattleId, playerId, database.SkillIds[i / 2]);
            Assert.AreEqual(i + 1, battle.Turns.Last().Number);
            Assert.AreEqual(i == 7 ? BattleStatus.InArbitration : BattleStatus.Pending, battle.Status);
        }

        using (var rejected = database.NewContext())
        {
            Assert.ThrowsExactly<BattleNotPendingException>(() =>
                Service(rejected).CastSkill(database.BattleId, database.FirstPlayerId, database.SkillIds[4]));
        }

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetByBattleId(database.BattleId)!;
        var persisted = BattleOf(saved, database.BattleId);
        AssertTurns(read, persisted, 8);
        Assert.AreEqual(BattleStatus.InArbitration, persisted.Status);
        Assert.IsNull(persisted.Winner);
        Assert.IsTrue(saved.Registrations.All(r => r.Status == RegistrationStatus.Accepted && r.Player.Elo == User.InitialElo));
    }

    private static BattleService Service(FarmeORTContext context) =>
        new(new TournamentRepository(context), new PlayerSkillRepository(context), new StandardEloCalculator());

    private static Battle BattleOf(Tournament tournament, int battleId) =>
        tournament.GetRounds().Single().Battles.Single(b => b.Id == battleId);

    private static void AssertTurns(FarmeORTContext read, Battle battle, int count)
    {
        Assert.HasCount(count, battle.Turns);
        Assert.AreEqual(count, read.BattleTurns.Count());
        CollectionAssert.AreEqual(Enumerable.Range(1, count).ToArray(), battle.Turns.Select(t => t.Number).ToArray());
        Assert.AreEqual(count, battle.Turns.Select(t => (t.Player.Id, t.Skill.Id)).Distinct().Count());
        foreach (var turn in battle.Turns)
        {
            var expected = battle.Participants.Single(p => p.PlaysFirst == (turn.Number % 2 == 1));
            Assert.AreEqual(expected.Registration.Player.Id, turn.Player.Id);
        }
    }

    private sealed class TurnDatabase : IDisposable
    {
        private readonly SqliteConnection connection = new("Data Source=:memory:");

        public TurnDatabase(int earlierTurns = 0)
        {
            connection.Open();
            using var seed = NewContext();
            seed.Database.EnsureCreated();
            var organizer = CreateUser("Organizer", Role.Organizer);
            var administrator = CreateUser("Administrator", Role.Administrator);
            var players = Enumerable.Range(0, 4).Select(i => CreateUser($"Player{i}", Role.Player)).ToArray();
            var skills = Enumerable.Range(0, 5).Select(i => new Skill
            {
                Code = $"AURA0{i}",
                Name = $"Skill {i}",
                Description = "Skill para verificar turnos concurrentes.",
                Category = SkillCategory.Gestual,
                Difficulty = 3,
            }).ToArray();
            seed.AddRange(organizer, administrator);
            seed.AddRange(players);
            seed.AddRange(skills);
            var today = DateOnly.FromDateTime(DateTime.Today);
            foreach (var player in players)
            {
                seed.AddRange(skills.Select(s => new PlayerSkill(player, s, 3, today)));
            }

            seed.SaveChanges();
            var tournament = new Tournament
            {
                Code = "AURA2026",
                Name = "Copa del Aura",
                Description = "Torneo para verificar turnos concurrentes.",
                Capacity = 4,
                OrganizerId = organizer.Id,
                EloRuleId = 1,
            };
            tournament.SetDates(today, today.AddDays(7));
            foreach (var player in players)
            {
                tournament.Register(player, []);
            }

            var repository = new TournamentRepository(seed);
            repository.Add(tournament);
            var registrations = tournament.Registrations;
            var battle = new Battle(registrations[0], registrations[1], firstPlaysFirst: true);
            tournament.Start([battle, new Battle(registrations[2], registrations[3], firstPlaysFirst: true)]);
            for (var i = 0; i < earlierTurns; i++)
            {
                battle.Cast(players[i % 2].Id, skills[i / 2].Id, skills, []);
            }

            repository.Update(tournament);
            TournamentId = tournament.Id;
            BattleId = battle.Id;
            OrganizerId = organizer.Id;
            FirstPlayerId = players[0].Id;
            SecondPlayerId = players[1].Id;
            SkillIds = skills.Select(s => s.Id).ToArray();
        }

        public int TournamentId { get; }
        public int BattleId { get; }
        public int OrganizerId { get; }
        public int FirstPlayerId { get; }
        public int SecondPlayerId { get; }
        public int[] SkillIds { get; }

        public FarmeORTContext NewContext() =>
            new(new DbContextOptionsBuilder<FarmeORTContext>().UseSqlite(connection).Options);

        public void Dispose() => connection.Dispose();

        private static User CreateUser(string nickname, Role role) =>
            new("Ana", "Prueba", $"{nickname}@example.com", nickname, "TestPassword#123",
                new DateTime(1995, 5, 10), role);
    }
}