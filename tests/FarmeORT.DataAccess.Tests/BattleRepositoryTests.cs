namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class BattleRepositoryTests
{
    [TestMethod]
    public void OnlyPlayersOfPendingBattlesHaveUnresolvedBattles()
    {
        using var database = new RepositoryDatabase();
        TournamentRepositoryTests.SaveStartedTournament(database);
        int winnerId, loserId, pendingId;
        using (var context = database.NewContext())
        {
            var repository = new TournamentRepository(context);
            var tournament = repository.GetById(1)!;
            var resolved = TournamentRepositoryTests.BattleOf(tournament, "Player0");
            winnerId = TournamentRepositoryTests.PlayerId(resolved, "Player0");
            loserId = TournamentRepositoryTests.PlayerId(resolved, "Player1");
            pendingId = TournamentRepositoryTests.PlayerId(TournamentRepositoryTests.BattleOf(tournament, "Player2"), "Player2");
            resolved.Resolve(winnerId, "Ganó por más aura.", 32, (winner, loser, _) => (winner, loser));
            repository.Update(tournament);
        }

        using var read = database.NewContext();
        var battles = new BattleRepository(read);
        Assert.IsTrue(battles.HasUnresolvedBattles(pendingId));
        Assert.IsFalse(battles.HasUnresolvedBattles(winnerId));
        Assert.IsFalse(battles.HasUnresolvedBattles(loserId));
        Assert.IsFalse(battles.HasUnresolvedBattles(int.MaxValue));
    }
}