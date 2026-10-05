using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class RoundTests
{
    [TestMethod]
    public void NegativeRoundNumberThrows()
    {
        var battle = new Battle(BattleTests.RegistrationFor(1), BattleTests.RegistrationFor(2), true);

        Assert.ThrowsExactly<ValidationException>(() => new Round(-1, [battle]));
    }

    [TestMethod]
    public void NullBattleInRoundThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Round(1, [null!]));
    }

    [TestMethod]
    public void MissingBattleCollectionThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Round(1, null!));
    }

    [TestMethod]
    public void RoundWithoutBattlesThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Round(1, []));
    }

    [TestMethod]
    public void RoundNumberBelowOneThrows()
    {
        var battle = new Battle(BattleTests.RegistrationFor(1), BattleTests.RegistrationFor(2), true);

        Assert.ThrowsExactly<ValidationException>(() => new Round(0, [battle]));
    }

    [TestMethod]
    public void RoundPreservesNumberAndCopiesBattles()
    {
        var battle = new Battle(BattleTests.RegistrationFor(1), BattleTests.RegistrationFor(2), true);
        var battles = new List<Battle> { battle };

        var round = new Round(1, battles);
        battles.Clear();

        Assert.AreEqual(1, round.Number);
        Assert.HasCount(1, round.Battles);
        Assert.AreSame(battle, round.Battles[0]);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<Battle>)round.Battles).Clear());
    }
}
