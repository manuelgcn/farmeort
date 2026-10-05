using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class BattleFactoryTests
{
    [TestMethod]
    public void HigherEloSecondPlayerStartsWithoutRandomness()
    {
        var random = new Mock<IRandomChoice>(MockBehavior.Strict);
        IBattleFactory factory = new BattleFactory(random.Object);
        var first = RegistrationFor(1, 1200);
        var second = RegistrationFor(2, 1500);

        var battle = factory.Create(first, second);

        Assert.AreSame(second, battle.CurrentParticipant.Registration);
        Assert.IsFalse(battle.Participants[0].PlaysFirst);
        Assert.IsTrue(battle.Participants[1].PlaysFirst);
        random.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void EqualEloUsesOneRandomChoicePerBattleAndPreservesEachStarter()
    {
        var random = new Mock<IRandomChoice>(MockBehavior.Strict);
        random.SetupSequence(choice => choice.ChooseFirst()).Returns(true).Returns(false);
        IBattleFactory factory = new BattleFactory(random.Object);
        var first = RegistrationFor(1, 1200);
        var second = RegistrationFor(2, 1200);

        var firstBattle = factory.Create(first, second);
        var secondBattle = factory.Create(first, second);
        first.Player.Elo = 1100;
        second.Player.Elo = 1400;

        Assert.AreSame(first, firstBattle.CurrentParticipant.Registration);
        Assert.IsTrue(firstBattle.Participants[0].PlaysFirst);
        Assert.IsFalse(firstBattle.Participants[1].PlaysFirst);
        Assert.AreSame(second, secondBattle.CurrentParticipant.Registration);
        Assert.IsFalse(secondBattle.Participants[0].PlaysFirst);
        Assert.IsTrue(secondBattle.Participants[1].PlaysFirst);
        random.Verify(choice => choice.ChooseFirst(), Times.Exactly(2));
        random.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void HigherEloFirstPlayerStartsWithoutRandomnessAndRemainsStarter()
    {
        var random = new Mock<IRandomChoice>(MockBehavior.Strict);
        IBattleFactory factory = new BattleFactory(random.Object);
        var first = RegistrationFor(1, 1500);
        var second = RegistrationFor(2, 1200);

        var battle = factory.Create(first, second);
        first.Player.Elo = 1100;
        second.Player.Elo = 1600;

        Assert.AreSame(first, battle.CurrentParticipant.Registration);
        Assert.IsTrue(battle.Participants[0].PlaysFirst);
        Assert.IsFalse(battle.Participants[1].PlaysFirst);
        Assert.AreEqual(1500, battle.Participants[0].EloBefore);
        Assert.AreEqual(1200, battle.Participants[1].EloBefore);
        random.VerifyNoOtherCalls();
    }

    private static Registration RegistrationFor(int playerId, int elo) =>
        new(new User("Pedro", "Perez", $"player{playerId}@farmeort.uy", $"player{playerId}",
            "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player)
        { Id = playerId, Elo = elo });
}