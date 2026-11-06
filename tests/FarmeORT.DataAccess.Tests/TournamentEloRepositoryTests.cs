using FarmeORT.Domain;

using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class TournamentEloRepositoryTests
{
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
