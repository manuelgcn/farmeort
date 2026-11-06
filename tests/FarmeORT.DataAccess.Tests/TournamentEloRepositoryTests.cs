using FarmeORT.Domain;

using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class TournamentEloRepositoryTests
{
    [TestMethod]
    public void ReferencedEloRuleCannotBeDeletedWithItsTournaments()
    {
        using var database = new RepositoryDatabase();
        using (var seed = database.NewContext())
        {
            var organizer = RepositoryDatabase.Organizer();
            seed.Add(organizer);
            seed.SaveChanges();
            new TournamentRepository(seed).Add(RepositoryDatabase.Tournament(organizer.Id));
        }

        using var write = database.NewContext();
        write.EloRules.Remove(write.EloRules.Single());

        Assert.ThrowsExactly<DbUpdateException>(() => write.SaveChanges());

        using var read = database.NewContext();
        Assert.AreEqual(1, read.Tournaments.Count());
        Assert.AreEqual(1, read.EloRules.Count());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SavingTournamentPreservesNewerSharedEloRule(bool detached)
    {
        using var database = new RepositoryDatabase();
        using (var seed = database.NewContext())
        {
            var organizer = RepositoryDatabase.Organizer();
            seed.Add(organizer);
            seed.SaveChanges();
            new TournamentRepository(seed).Add(RepositoryDatabase.Tournament(organizer.Id));
        }

        using var stale = database.NewContext();
        var tournament = new TournamentRepository(stale).GetById(1)!;
        if (detached)
        {
            stale.ChangeTracker.Clear();
        }

        using (var newer = database.NewContext())
        {
            var rule = newer.EloRules.Single();
            rule.Name = "Estándar actualizada";
            rule.KFactor = 48;
            newer.SaveChanges();
        }

        tournament.Name = "Nuevo nombre del torneo";
        new TournamentRepository(stale).Update(tournament);

        using var read = database.NewContext();
        var saved = new TournamentRepository(read).GetById(1)!;
        Assert.AreEqual("Nuevo nombre del torneo", saved.Name);
        Assert.AreEqual("Estándar actualizada", saved.EloRule.Name);
        Assert.AreEqual(48, saved.EloRule.KFactor);
    }

    [TestMethod]
    [DataRow("id")]
    [DataRow("all")]
    [DataRow("filter")]
    [DataRow("battle")]
    public void TournamentQueriesLoadAssignedEloRule(string query)
    {
        using var database = new RepositoryDatabase();
        int tournamentId;
        int battleId;
        using (var seed = database.NewContext())
        {
            var organizer = RepositoryDatabase.Organizer();
            var first = RepositoryDatabase.Player("First");
            var second = RepositoryDatabase.Player("Second");
            seed.AddRange(organizer, first, second);
            seed.SaveChanges();
            var tournament = RepositoryDatabase.Tournament(organizer.Id);
            tournament.EloRuleId = 1;
            var firstRegistration = tournament.Register(first, []);
            var secondRegistration = tournament.Register(second, []);
            var battle = new Battle(firstRegistration, secondRegistration, true);
            tournament.AddRound([battle]);
            new TournamentRepository(seed).Add(tournament);
            tournamentId = tournament.Id;
            battleId = battle.Id;
        }

        using var read = database.NewContext();
        var repository = new TournamentRepository(read);
        var saved = query switch
        {
            "id" => repository.GetById(tournamentId)!,
            "all" => repository.GetAll().Single(),
            "filter" => repository.GetAll(t => t.Id == tournamentId).Single(),
            _ => repository.GetByBattleId(battleId)!,
        };

        Assert.IsNotNull(saved.EloRule);
        Assert.AreEqual(1, saved.EloRuleId);
        Assert.AreEqual("Estándar", saved.EloRule.Name);
        Assert.AreEqual(32, saved.EloRule.KFactor);
    }
}
