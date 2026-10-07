using FarmeORT.Domain;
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

        battle.Resolve(SecondPlayerId, "El rival abandonó la batalla.", (winnerElo, loserElo) => (winnerElo, loserElo));

        Assert.AreEqual(SecondPlayerId, RoundResponse.FromEntity(round).Battles.Single().WinnerId);
    }

    private static Battle NewBattle() =>
        new(new Registration(PlayerFor(FirstPlayerId)), new Registration(PlayerFor(SecondPlayerId)), firstPlaysFirst: true);

    private static User PlayerFor(int id) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "hash", new DateTime(2000, 1, 1), Role.Player)
        {
            Id = id,
        };
}
