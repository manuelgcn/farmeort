using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class BattleTests
{
    [TestMethod]
    public void MissingSecondRegistrationThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Battle(RegistrationFor(1), null!, true));
    }

    [TestMethod]
    public void FirstStarterAndParticipantsCannotBeReplacedThroughCollection()
    {
        var battle = new Battle(RegistrationFor(1), RegistrationFor(2), true);

        Assert.IsTrue(battle.Participants[0].PlaysFirst);
        Assert.IsFalse(battle.Participants[1].PlaysFirst);
        Assert.AreSame(battle.Participants[0], battle.CurrentParticipant);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<BattleParticipant>)battle.Participants).Clear());
        Assert.HasCount(2, battle.Participants);
    }

    [TestMethod]
    public void SameRegistrationCannotParticipateTwice()
    {
        var registration = RegistrationFor(1);

        Assert.ThrowsExactly<ValidationException>(() => new Battle(registration, registration, true));
    }

    [TestMethod]
    public void TwoRegistrationsOfTheSamePlayerThrow()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Battle(RegistrationFor(1), RegistrationFor(1), true));
    }

    [TestMethod]
    public void MissingFirstRegistrationThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => new Battle(null!, RegistrationFor(2), true));
    }

    [TestMethod]
    public void NewBattleCapturesParticipantsAndInitialState()
    {
        var first = RegistrationFor(1, 1500);
        var second = RegistrationFor(2, 1300);

        var battle = new Battle(first, second, firstPlaysFirst: false);
        first.Player.Elo = 1600;
        second.Player.Elo = 1200;

        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.HasCount(2, battle.Participants);
        Assert.AreSame(first, battle.Participants[0].Registration);
        Assert.AreSame(second, battle.Participants[1].Registration);
        Assert.AreEqual(1500, battle.Participants[0].EloBefore);
        Assert.AreEqual(1300, battle.Participants[1].EloBefore);
        Assert.IsFalse(battle.Participants[0].PlaysFirst);
        Assert.IsTrue(battle.Participants[1].PlaysFirst);
        Assert.AreSame(battle.Participants[1], battle.CurrentParticipant);
        Assert.IsFalse(battle.Participants[0].IsWinner);
        Assert.IsFalse(battle.Participants[1].IsWinner);
        Assert.IsNull(battle.Participants[0].EloAfter);
        Assert.IsNull(battle.Participants[1].EloAfter);
        Assert.IsNull(battle.VerdictComment);
        Assert.IsNull(battle.FinishedAt);
    }

    internal static Registration RegistrationFor(int playerId, int elo = User.InitialElo) =>
        new(new User("Pedro", "Perez", $"player{playerId}@farmeort.uy", $"player{playerId}",
            "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player)
        { Id = playerId, Elo = elo });
}