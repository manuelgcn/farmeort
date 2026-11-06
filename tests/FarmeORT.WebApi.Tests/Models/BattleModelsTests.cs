using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Battles;
using FarmeORT.Models.Rounds;

namespace FarmeORT.WebApi.Tests.Models;

[TestClass]
public sealed class BattleModelsTests
{
    private const int FirstPlayerId = 1;
    private const int SecondPlayerId = 2;

    [TestMethod]
    public void RoundBattleShowsTheWinnerOnceResolved()
    {
        var battle = NewBattle();
        var round = new Round(1, [battle]);
        Assert.IsNull(RoundResponse.FromEntity(round).Battles.Single().WinnerId);

        battle.Resolve(SecondPlayerId, "El rival abandonó la batalla.", 32, (winnerElo, loserElo, _) => (winnerElo, loserElo));

        Assert.AreEqual(SecondPlayerId, RoundResponse.FromEntity(round).Battles.Single().WinnerId);
    }

    [TestMethod]
    public void BattleSummaryShowsWhosTurnItIsOnlyWhilePending()
    {
        var battle = NewBattle();
        Assert.AreEqual(FirstPlayerId, SummaryOf(battle).CurrentPlayerId);

        battle.Cast(FirstPlayerId, 1, [new Skill { Id = 1 }], []);
        Assert.AreEqual(SecondPlayerId, SummaryOf(battle).CurrentPlayerId);

        battle.Resolve(FirstPlayerId, "El rival abandonó la batalla.", 32, (winnerElo, loserElo, _) => (winnerElo, loserElo));
        Assert.IsNull(SummaryOf(battle).CurrentPlayerId);
    }

    private static BattleSummaryResponse SummaryOf(Battle battle) =>
        BattleSummaryResponse.FromEntity(new BattleDetail(TournamentId: 1, Round: 1, battle));

    private static Battle NewBattle() =>
        new(new Registration(PlayerFor(FirstPlayerId)), new Registration(PlayerFor(SecondPlayerId)), firstPlaysFirst: true);

    private static User PlayerFor(int id) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "hash", new DateTime(2000, 1, 1), Role.Player)
        {
            Id = id,
        };
}