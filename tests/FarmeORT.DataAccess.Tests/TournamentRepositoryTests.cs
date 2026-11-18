using FarmeORT.Domain;
using FarmeORT.Exceptions;

using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class TournamentRepositoryTests
{
    [TestMethod]
    public void DetachedTournamentRenameDoesNotWriteUnchangedUsers()
    {
        using var database = new RepositoryDatabase();
        var player = RepositoryDatabase.Player();
        using (var seed = database.NewContext())
        {
            var organizer = RepositoryDatabase.Organizer();
            seed.AddRange(organizer, player);
            seed.SaveChanges();
            var tournament = RepositoryDatabase.Tournament(organizer.Id);
            tournament.Register(player, []);
            new TournamentRepository(seed).Add(tournament);
        }

        using var write = database.NewContext();
        var repository = new TournamentRepository(write);
        var detached = repository.GetById(1)!;
        write.ChangeTracker.Clear();
        detached.Name = "Nombre de torneo actualizado";
        var modifiedUsers = -1;
        write.SavingChanges += (_, _) =>
        {
            write.ChangeTracker.DetectChanges();
            modifiedUsers = write.ChangeTracker.Entries<User>().Count(entry => entry.State == EntityState.Modified);
        };

        repository.Update(detached);

        Assert.AreEqual(0, modifiedUsers, "Una actualización del torneo no debe marcar sus referencias de User como modificadas.");
        using var read = database.NewContext();
        Assert.AreEqual(player.ConcurrencyToken, read.Users.Single(u => u.Id == player.Id).ConcurrencyToken);
        Assert.AreEqual("Nombre de torneo actualizado", new TournamentRepository(read).GetById(1)!.Name);
    }

    [TestMethod]
    public void UpdateOfStaleTournamentThrowsAndPreservesFirstWrite()
    {
        using var database = new RepositoryDatabase();
        using (var seed = database.NewContext())
        {
            var organizer = RepositoryDatabase.Organizer();
            seed.Add(organizer);
            seed.SaveChanges();
            new TournamentRepository(seed).Add(RepositoryDatabase.Tournament(organizer.Id));
        }

        using var first = database.NewContext();
        using var second = database.NewContext();
        var firstRepository = new TournamentRepository(first);
        var secondRepository = new TournamentRepository(second);
        var firstTournament = firstRepository.GetById(1)!;
        var staleTournament = secondRepository.GetById(1)!;
        firstTournament.Name = "Primera escritura";
        staleTournament.Name = "Escritura obsoleta";

        firstRepository.Update(firstTournament);

        Assert.ThrowsExactly<ConcurrentModificationException>(() => secondRepository.Update(staleTournament));
        using var read = database.NewContext();
        Assert.AreEqual("Primera escritura", new TournamentRepository(read).GetById(1)!.Name);
    }

    [TestMethod]
    public void ChildOnlyUpdatesRejectStaleTurnsAndRollBackTheirInsertion()
    {
        using var database = new RepositoryDatabase();
        var skills = SaveStartedTournament(database, "AURA01", "AURA02");
        using var first = database.NewContext();
        using var second = database.NewContext();
        var firstRepository = new TournamentRepository(first);
        var secondRepository = new TournamentRepository(second);
        var firstTournament = firstRepository.GetById(1)!;
        var staleTournament = secondRepository.GetById(1)!;
        var originalToken = firstTournament.ConcurrencyToken;
        Assert.AreEqual(originalToken, staleTournament.ConcurrencyToken);
        var firstBattle = BattleOf(firstTournament, "Player0");
        var staleBattle = BattleOf(staleTournament, "Player0");
        firstBattle.Cast(PlayerId(firstBattle, "Player1"), skills[0].Id, first.Skills.ToList(), []);
        staleBattle.Cast(PlayerId(staleBattle, "Player1"), skills[1].Id, second.Skills.ToList(), []);

        firstRepository.Update(firstTournament);

        Assert.AreNotEqual(originalToken, firstTournament.ConcurrencyToken);
        Assert.AreEqual(originalToken, second.Entry(staleTournament).Property(t => t.ConcurrencyToken).OriginalValue);
        Assert.ThrowsExactly<ConcurrentModificationException>(() => secondRepository.Update(staleTournament));
        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(1)!;
        Assert.AreEqual(firstTournament.ConcurrencyToken, saved.ConcurrencyToken);
        var savedBattle = BattleOf(saved, "Player0");
        Assert.HasCount(1, savedBattle.Turns);
        Assert.AreEqual(skills[0].Id, savedBattle.Turns.Single().Skill.Id);
        Assert.HasCount(1, read.BattleTurns.ToList());
    }

    [TestMethod]
    public void EveryUpdateRenewsTokenAndAllowsAnotherWriteFromTheSameContext()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        var organizer = RepositoryDatabase.Organizer();
        context.Add(organizer);
        context.SaveChanges();
        var repository = new TournamentRepository(context);
        var tournament = repository.Add(RepositoryDatabase.Tournament(organizer.Id));
        var initialToken = tournament.ConcurrencyToken;
        Assert.AreNotEqual(Guid.Empty, initialToken);

        repository.Update(tournament);
        var firstToken = tournament.ConcurrencyToken;
        repository.Update(tournament);

        Assert.AreNotEqual(initialToken, firstToken);
        Assert.AreNotEqual(firstToken, tournament.ConcurrencyToken);
        using var read = database.NewContext();
        Assert.AreEqual(tournament.ConcurrencyToken, new TournamentRepository(read).GetById(tournament.Id)!.ConcurrencyToken);
    }

    [TestMethod]
    public void DetachedTournamentKeepsItsOriginalTokenAndRejectsAStaleWrite()
    {
        using var database = new RepositoryDatabase();
        using (var seed = database.NewContext())
        {
            var organizer = RepositoryDatabase.Organizer();
            seed.Add(organizer);
            seed.SaveChanges();
            new TournamentRepository(seed).Add(RepositoryDatabase.Tournament(organizer.Id));
        }

        using var first = database.NewContext();
        using var second = database.NewContext();
        var current = new TournamentRepository(first).GetById(1)!;
        var stale = new TournamentRepository(second).GetById(1)!;
        first.ChangeTracker.Clear();
        second.ChangeTracker.Clear();
        using (var write = database.NewContext())
        {
            current.Name = "Primera escritura";
            new TournamentRepository(write).Update(current);
        }

        using var staleWrite = database.NewContext();
        stale.Name = "Escritura obsoleta";
        Assert.ThrowsExactly<ConcurrentModificationException>(() => new TournamentRepository(staleWrite).Update(stale));
        using var read = database.NewContext();
        Assert.AreEqual("Primera escritura", new TournamentRepository(read).GetById(1)!.Name);
    }

    [TestMethod]
    public void AddedTournamentIsReadBackWithItsRegistrationsAndPlayers()
    {
        using var database = new RepositoryDatabase();
        var organizer = RepositoryDatabase.Organizer();
        var player = RepositoryDatabase.Player();
        using (var context = database.NewContext())
        {
            context.AddRange(organizer, player);
            context.SaveChanges();
            var tournament = RepositoryDatabase.Tournament(organizer.Id);
            tournament.Register(player, []);
            Assert.AreSame(tournament, new TournamentRepository(context).Add(tournament));
        }

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(1)!;
        Assert.AreEqual("AURA2026", saved.Code);
        Assert.AreEqual(player.Nickname, saved.Registrations.Single().Player.Nickname);
        Assert.IsNull(new TournamentRepository(read).GetById(int.MaxValue));
    }

    [TestMethod]
    public void UpdatePersistsNewAndCancelledRegistrations()
    {
        using var database = new RepositoryDatabase();
        var organizer = RepositoryDatabase.Organizer();
        var player = RepositoryDatabase.Player();
        var other = RepositoryDatabase.Player("OtherPlayer");
        using (var context = database.NewContext())
        {
            context.AddRange(organizer, player, other);
            context.SaveChanges();
            var tournament = RepositoryDatabase.Tournament(organizer.Id);
            tournament.Register(player, []);
            new TournamentRepository(context).Add(tournament);
        }

        using (var context = database.NewContext())
        {
            var repository = new TournamentRepository(context);
            var tournament = repository.GetById(1)!;
            tournament.CancelRegistration(tournament.Registrations.Single().Id, player);
            tournament.Register(context.Users.Single(user => user.Id == other.Id), []);
            repository.Update(tournament);
        }

        using var read = database.NewContext();
        var registrations = new TournamentRepository(read).GetById(1)!.Registrations;
        Assert.HasCount(2, registrations);
        Assert.AreEqual(RegistrationStatus.Cancelled, registrations.Single(r => r.Player.Id == player.Id).Status);
        Assert.AreEqual(RegistrationStatus.Accepted, registrations.Single(r => r.Player.Id == other.Id).Status);
    }

    [TestMethod]
    public void ExistsByCodeIgnoresCaseAndTheExcludedTournament()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        var organizer = RepositoryDatabase.Organizer();
        context.Add(organizer);
        context.SaveChanges();
        var repository = new TournamentRepository(context);
        var tournament = repository.Add(RepositoryDatabase.Tournament(organizer.Id));

        Assert.IsTrue(repository.ExistsByCode("aura2026"));
        Assert.IsFalse(repository.ExistsByCode("AURA2026", tournament.Id));
        Assert.IsFalse(repository.ExistsByCode("OTRO2026"));
    }

    // Simula dos pedidos simultáneos que pasaron el chequeo del servicio: el índice único rechaza el segundo.
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void WriteOfCodeSavedConcurrentlyThrowsCodeAlreadyExists(bool update)
    {
        using var database = new RepositoryDatabase();
        var organizer = RepositoryDatabase.Organizer();
        Tournament other;
        using (var context = database.NewContext())
        {
            context.Add(organizer);
            context.SaveChanges();
            other = RepositoryDatabase.Tournament(organizer.Id, "OTRO2026");
            new TournamentRepository(context).Add(RepositoryDatabase.Tournament(organizer.Id));
            if (update)
            {
                new TournamentRepository(context).Add(other);
            }
        }

        using var write = database.NewContext();
        var repository = new TournamentRepository(write);
        if (update)
        {
            other.Code = "AURA2026";
        }

        var error = Assert.ThrowsExactly<TournamentCodeAlreadyExistsException>(() =>
        {
            if (update)
            {
                repository.Update(other);
            }
            else
            {
                repository.Add(RepositoryDatabase.Tournament(organizer.Id));
            }
        });
        Assert.AreEqual("Ya existe un torneo con el código 'AURA2026'.", error.Message);
    }

    [TestMethod]
    public void GetAllListsEveryTournamentOrOnlyThoseMatchingATranslatedFilter()
    {
        using var database = new RepositoryDatabase();
        using (var context = database.NewContext())
        {
            var organizer = RepositoryDatabase.Organizer();
            context.Add(organizer);
            context.SaveChanges();
            var repository = new TournamentRepository(context);
            var withSkill = RepositoryDatabase.Tournament(organizer.Id);
            withSkill.RequiredSkillIds = [7];
            repository.Add(withSkill);
            repository.Add(RepositoryDatabase.Tournament(organizer.Id, "OTRO2026"));
        }

        using var read = database.NewContext();
        var queries = new TournamentRepository(read);
        Assert.HasCount(2, queries.GetAll());
        var filtered = queries.GetAll(tournament =>
            tournament.RequiredSkillIds.Contains(7) && tournament.Name.ToUpper().Contains("AURA")).ToList();
        Assert.AreEqual("AURA2026", filtered.Single().Code);
    }

    [TestMethod]
    public void StartedTournamentIsReadBackWithItsRoundBattlesAndParticipants()
    {
        using var database = new RepositoryDatabase();
        SaveStartedTournament(database);

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(1)!;
        Assert.AreEqual(TournamentStatus.InProgress, saved.Status);
        var round = saved.GetRounds().Single();
        Assert.AreEqual(1, round.Number);
        Assert.HasCount(2, round.Battles);
        var battle = BattleOf(saved, "Player0");
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.AreEqual("Player1", battle.CurrentParticipant.Registration.Player.Nickname);
        Assert.AreEqual(User.InitialElo, battle.CurrentParticipant.EloBefore);
        Assert.IsTrue(battle.Participants.All(p => saved.Registrations.Contains(p.Registration)));
    }

    [TestMethod]
    public void CastTurnsAreReadBackInOrderWithTheirPlayerAndSkill()
    {
        using var database = new RepositoryDatabase();
        var skills = SaveStartedTournament(database, "AURA01", "AURA02");
        using (var context = database.NewContext())
        {
            var repository = new TournamentRepository(context);
            var tournament = repository.GetById(1)!;
            var battle = BattleOf(tournament, "Player0");
            var repertoire = context.Skills.ToList();
            battle.Cast(PlayerId(battle, "Player1"), skills[0].Id, repertoire, []);
            battle.Cast(PlayerId(battle, "Player0"), skills[0].Id, repertoire, []);
            battle.Cast(PlayerId(battle, "Player1"), skills[1].Id, repertoire, []);
            repository.Update(tournament);
        }

        using var read = database.NewContext();
        var saved = BattleOf(new TournamentRepository(read).GetById(1)!, "Player0");
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, saved.Turns.Select(turn => turn.Number).ToArray());
        CollectionAssert.AreEqual(new[] { "Player1", "Player0", "Player1" }, saved.Turns.Select(turn => turn.Player.Nickname).ToArray());
        CollectionAssert.AreEqual(new[] { "AURA01", "AURA01", "AURA02" }, saved.Turns.Select(turn => turn.Skill.Code).ToArray());
        Assert.AreEqual("Player0", saved.CurrentParticipant.Registration.Player.Nickname);
    }

    [TestMethod]
    public void CastTurnPreservesItsCastAtWhenReadThroughANewContext()
    {
        using var database = new RepositoryDatabase();
        var skills = SaveStartedTournament(database, "AURA01");
        DateTime castAt;
        using (var context = database.NewContext())
        {
            var repository = new TournamentRepository(context);
            var tournament = repository.GetById(1)!;
            var battle = BattleOf(tournament, "Player0");
            var before = DateTime.UtcNow;

            var turn = battle.Cast(PlayerId(battle, "Player1"), skills[0].Id, context.Skills.ToList(), []);

            Assert.IsTrue(turn.CastAt >= before && turn.CastAt <= DateTime.UtcNow);
            Assert.AreEqual(DateTimeKind.Utc, turn.CastAt.Kind);
            castAt = turn.CastAt;
            repository.Update(tournament);
        }

        using var read = database.NewContext();
        var saved = BattleOf(new TournamentRepository(read).GetById(1)!, "Player0");
        Assert.AreEqual(castAt, saved.Turns.Single().CastAt);
    }

    [TestMethod]
    public void CancelledTournamentIsReadBackWithItsBattlesCancelled()
    {
        using var database = new RepositoryDatabase();
        SaveStartedTournament(database);
        using (var context = database.NewContext())
        {
            var repository = new TournamentRepository(context);
            var tournament = repository.GetById(1)!;
            tournament.Cancel();
            repository.Update(tournament);
        }

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(1)!;
        Assert.IsTrue(saved.GetRounds().SelectMany(round => round.Battles)
            .All(battle => battle.Status == BattleStatus.Cancelled));
    }

    [TestMethod]
    public void SuspensionReasonMappingIsOptionalAndHoldsTwoHundredChars()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        var reason = context.Model.FindEntityType(typeof(Tournament))!.FindProperty(nameof(Tournament.SuspensionReason))!;

        Assert.AreEqual(200, reason.GetMaxLength());
        Assert.IsTrue(reason.IsNullable);
    }

    [TestMethod]
    public void SuspendedTournamentIsReadBackWithItsReasonAndLosesItWhenResumed()
    {
        using var database = new RepositoryDatabase();
        SaveStartedTournament(database);
        using (var context = database.NewContext())
        {
            var repository = new TournamentRepository(context);
            var tournament = repository.GetById(1)!;
            tournament.Suspend("Corte de luz en la sede");
            repository.Update(tournament);
        }

        using (var read = database.NewContext())
        {
            var repository = new TournamentRepository(read);
            var suspended = repository.GetById(1)!;
            Assert.AreEqual(TournamentStatus.Suspended, suspended.Status);
            Assert.AreEqual("Corte de luz en la sede", suspended.SuspensionReason);
            suspended.Resume();
            repository.Update(suspended);
        }

        using var again = database.NewContext();
        var resumed = new TournamentRepository(again).GetById(1)!;
        Assert.AreEqual(TournamentStatus.InProgress, resumed.Status);
        Assert.IsNull(resumed.SuspensionReason);
    }

    [TestMethod]
    public void ResolvedBattleIsReadBackWithItsWinnerVerdictAndElo()
    {
        using var database = new RepositoryDatabase();
        SaveStartedTournament(database);
        int winnerId;
        using (var context = database.NewContext())
        {
            var repository = new TournamentRepository(context);
            var tournament = repository.GetById(1)!;
            var battle = BattleOf(tournament, "Player0");
            winnerId = PlayerId(battle, "Player0");
            battle.Resolve(winnerId, "Ganó por más aura.", 32, (winner, loser, _) => (winner + 16, loser - 16));
            repository.Update(tournament);
        }

        using var read = database.NewContext();
        var saved = BattleOf(new TournamentRepository(read).GetById(1)!, "Player0");
        Assert.AreEqual(BattleStatus.Finished, saved.Status);
        Assert.AreEqual(winnerId, saved.Winner!.Registration.Player.Id);
        Assert.AreEqual(User.InitialElo + 16, saved.Winner.EloAfter);
        Assert.AreEqual(User.InitialElo + 16, saved.Winner.Registration.Player.Elo);
        Assert.AreEqual("Ganó por más aura.", saved.VerdictComment);
        Assert.IsNotNull(saved.FinishedAt);
        var loser = saved.Participants.Single(participant => participant != saved.Winner);
        Assert.AreEqual(User.InitialElo - 16, loser.EloAfter);
        Assert.AreEqual(RegistrationStatus.Eliminated, loser.Registration.Status);
    }

    // La base guarda datetime2 sin zona: sin marcarlas, la API las devolvería sin la Z que avisa que son UTC.
    [TestMethod]
    public void DatesWithTimeAreReadBackAsUtc()
    {
        using var database = new RepositoryDatabase();
        var skills = SaveStartedTournament(database, "AURA01");
        using (var context = database.NewContext())
        {
            var repository = new TournamentRepository(context);
            var tournament = repository.GetById(1)!;
            var battle = BattleOf(tournament, "Player0");
            battle.Cast(PlayerId(battle, "Player1"), skills[0].Id, context.Skills.ToList(), []);
            battle.Resolve(PlayerId(battle, "Player1"), "Ganó por más aura.", 32, (winner, loser, _) => (winner + 16, loser - 16));
            repository.Update(tournament);
        }

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(1)!;
        var savedBattle = BattleOf(saved, "Player0");
        Assert.AreEqual(DateTimeKind.Utc, saved.Registrations[0].RegisteredAt.Kind);
        Assert.AreEqual(DateTimeKind.Utc, savedBattle.Turns.Single().CastAt.Kind);
        Assert.AreEqual(DateTimeKind.Utc, savedBattle.FinishedAt!.Value.Kind);
    }

    [TestMethod]
    public void GetByBattleIdReturnsTheTournamentThatContainsTheBattle()
    {
        using var database = new RepositoryDatabase();
        SaveStartedTournament(database);
        using (var context = database.NewContext())
        {
            context.Add(RepositoryDatabase.Tournament(context.Users.First().Id, "OTRO2026"));
            context.SaveChanges();
        }

        using var read = database.NewContext();
        var queries = new TournamentRepository(read);
        var battleId = BattleOf(queries.GetById(1)!, "Player2").Id;
        var found = queries.GetByBattleId(battleId)!;
        Assert.AreEqual("AURA2026", found.Code);
        Assert.HasCount(2, found.GetRounds().Single().Battles);
        Assert.IsNull(queries.GetByBattleId(int.MaxValue));
    }

    // Guarda un torneo iniciado con dos batallas (Player0 contra Player1, que abre, y Player2 contra Player3) y las skills dadas.
    internal static Skill[] SaveStartedTournament(RepositoryDatabase database, params string[] skillCodes)
    {
        using var context = database.NewContext();
        var skills = skillCodes.Select(RepositoryDatabase.Skill).ToArray();
        context.AddRange(skills);
        var repository = new TournamentRepository(context);
        var tournament = repository.Add(FullTournament(context));
        var registrations = tournament.Registrations;
        tournament.Start([
            new Battle(registrations[0], registrations[1], firstPlaysFirst: false),
            new Battle(registrations[2], registrations[3], firstPlaysFirst: true),
        ]);
        repository.Update(tournament);
        return skills;
    }

    internal static Battle BattleOf(Tournament tournament, string nickname) => tournament.GetRounds()
        .SelectMany(round => round.Battles)
        .Single(battle => battle.Participants.Any(participant => participant.Registration.Player.Nickname == nickname));

    internal static int PlayerId(Battle battle, string nickname) => battle.Participants
        .Single(participant => participant.Registration.Player.Nickname == nickname).Registration.Player.Id;

    // Torneo de cupo 4 con sus cuatro jugadores inscriptos (Player0 a Player3).
    private static Tournament FullTournament(FarmeORTContext context)
    {
        var organizer = RepositoryDatabase.Organizer();
        var players = Enumerable.Range(0, 4).Select(i => RepositoryDatabase.Player($"Player{i}")).ToList();
        context.Add(organizer);
        context.AddRange(players);
        context.SaveChanges();
        var tournament = RepositoryDatabase.Tournament(organizer.Id);
        players.ForEach(player => tournament.Register(player, []));
        return tournament;
    }
}