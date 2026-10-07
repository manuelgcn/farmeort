using FarmeORT.Domain;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class TournamentRepositoryTests
{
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
        using (var context = database.NewContext())
        {
            var repository = new TournamentRepository(context);
            var tournament = repository.Add(FullTournament(context));
            var registrations = tournament.Registrations;
            tournament.Start([
                new Battle(registrations[0], registrations[1], firstPlaysFirst: false),
                new Battle(registrations[2], registrations[3], firstPlaysFirst: true),
            ]);
            repository.Update(tournament);
        }

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(1)!;
        Assert.AreEqual(TournamentStatus.InProgress, saved.Status);
        var round = saved.GetRounds().Single();
        Assert.AreEqual(1, round.Number);
        Assert.HasCount(2, round.Battles);
        var battle = round.Battles.Single(b => b.Participants.Any(p => p.Registration.Player.Nickname == "Player0"));
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.AreEqual("Player1", battle.CurrentParticipant.Registration.Player.Nickname);
        Assert.AreEqual(User.InitialElo, battle.CurrentParticipant.EloBefore);
        Assert.IsTrue(battle.Participants.All(p => saved.Registrations.Contains(p.Registration)));
    }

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
