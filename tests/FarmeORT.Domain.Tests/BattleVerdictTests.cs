using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class BattleVerdictTests
{
    private const int FirstPlayerId = 1;
    private const int SecondPlayerId = 2;
    private const string Comment = "El rival abandonó la batalla.";

    [TestMethod]
    public void ResolvePassesTheCurrentKFactorToTheCalculation()
    {
        var battle = NewBattle();

        battle.Resolve(SecondPlayerId, Comment, 64,
            (winnerElo, loserElo, kFactor) => (winnerElo + (kFactor / 2), loserElo - (kFactor / 2)));

        Assert.AreEqual(1232, battle.Participants[1].EloAfter);
        Assert.AreEqual(1168, battle.Participants[0].EloAfter);
    }

    [TestMethod]
    public void ResolvingDeclaresTheWinnerAndFinishesTheBattle()
    {
        var battle = BattleInArbitration();

        battle.Resolve(SecondPlayerId, Comment, 32, NoEloChange);

        Assert.AreEqual(BattleStatus.Finished, battle.Status);
        Assert.AreEqual(SecondPlayerId, battle.Winner!.Registration.Player.Id);
        Assert.AreEqual(Comment, battle.VerdictComment);
        Assert.IsNotNull(battle.FinishedAt);
    }

    [TestMethod]
    public void CommentShorterThanTenCharsThrows()
    {
        var battle = BattleInArbitration();

        Assert.ThrowsExactly<ValidationException>(() => battle.Resolve(SecondPlayerId, "  123456789  ", 32, NoEloChange));
        Assert.AreEqual(BattleStatus.InArbitration, battle.Status);
    }

    [TestMethod]
    public void MissingCommentThrows()
    {
        var battle = BattleInArbitration();

        Assert.ThrowsExactly<ValidationException>(() => battle.Resolve(SecondPlayerId, null, 32, NoEloChange));
        Assert.AreEqual(BattleStatus.InArbitration, battle.Status);
    }

    [TestMethod]
    public void CommentLongerThanFiveHundredCharsThrows()
    {
        var battle = BattleInArbitration();

        Assert.ThrowsExactly<ValidationException>(() => battle.Resolve(SecondPlayerId, new string('a', 501), 32, NoEloChange));
        Assert.AreEqual(BattleStatus.InArbitration, battle.Status);
    }

    [TestMethod]
    public void WinnerOutsideTheBattleThrows()
    {
        var battle = BattleInArbitration();

        Assert.ThrowsExactly<WinnerNotAParticipantException>(() => battle.Resolve(3, Comment, 32, NoEloChange));
        Assert.AreEqual(BattleStatus.InArbitration, battle.Status);
    }

    [TestMethod]
    public void FinishedBattleCannotBeResolvedAgain()
    {
        var battle = BattleInArbitration();
        battle.Resolve(SecondPlayerId, Comment, 32, NoEloChange);

        Assert.ThrowsExactly<BattleNotResolvableException>(
            () => battle.Resolve(FirstPlayerId, "Otro fallo distinto.", 32, NoEloChange));
        Assert.AreEqual(SecondPlayerId, battle.Winner!.Registration.Player.Id);
        Assert.AreEqual(Comment, battle.VerdictComment);
    }

    [TestMethod]
    public void LoserRegistrationIsEliminated()
    {
        var battle = BattleInArbitration();

        battle.Resolve(SecondPlayerId, Comment, 32, NoEloChange);

        Assert.AreEqual(RegistrationStatus.Eliminated, battle.Participants[0].Registration.Status);
        Assert.AreEqual(RegistrationStatus.Accepted, battle.Participants[1].Registration.Status);
    }

    [TestMethod]
    public void BothPlayersTakeTheEloComputedFromTheirPreviousElo()
    {
        var battle = new Battle(BattleTests.RegistrationFor(FirstPlayerId, 1500),
            BattleTests.RegistrationFor(SecondPlayerId, 1300), firstPlaysFirst: true);
        (int, int)? receivedElos = null;

        battle.Resolve(SecondPlayerId, Comment, 32, (winnerElo, loserElo, _) =>
        {
            receivedElos = (winnerElo, loserElo);
            return (1324, 1476);
        });

        Assert.AreEqual((1300, 1500), receivedElos);
        Assert.AreEqual(1476, battle.Participants[0].EloAfter);
        Assert.AreEqual(1324, battle.Participants[1].EloAfter);
        Assert.AreEqual(1476, battle.Participants[0].Registration.Player.Elo);
        Assert.AreEqual(1324, battle.Participants[1].Registration.Player.Elo);
    }

    [TestMethod]
    public void EloBeforeIsTheEloAtTheVerdictNotAtTheCreation()
    {
        var battle = NewBattle();
        battle.Participants[1].Registration.Player.Elo = 1216;

        battle.Resolve(SecondPlayerId, Comment, 32, (_, _, _) => (1230, 1186));

        Assert.AreEqual(1216, battle.Participants[1].EloBefore);
        Assert.AreEqual(1230, battle.Participants[1].EloAfter);
    }

    private static (int WinnerElo, int LoserElo) NoEloChange(int winnerElo, int loserElo, int kFactor) => (winnerElo, loserElo);

    private static Battle BattleInArbitration()
    {
        var battle = NewBattle();
        List<Skill> repertoire = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 }, new() { Id = 4 }];
        foreach (var skill in repertoire)
        {
            battle.Cast(FirstPlayerId, skill.Id, repertoire, []);
            battle.Cast(SecondPlayerId, skill.Id, repertoire, []);
        }

        return battle;
    }

    private static Battle NewBattle() =>
        new(BattleTests.RegistrationFor(FirstPlayerId), BattleTests.RegistrationFor(SecondPlayerId), firstPlaysFirst: true);
}
