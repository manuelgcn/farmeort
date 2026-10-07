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
}
