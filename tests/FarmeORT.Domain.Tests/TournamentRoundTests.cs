using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class TournamentRoundTests
{
    [TestMethod]
    public void RepeatedParticipantRejectsRoundWithoutMutatingTournament()
    {
        var tournament = new Tournament();
        var first = BattleTests.RegistrationFor(1);
        var second = BattleTests.RegistrationFor(2);
        var third = BattleTests.RegistrationFor(3);
        tournament.Registrations.AddRange([first, second, third]);

        Assert.ThrowsExactly<RoundParticipantRepeatedException>(() => tournament.AddRound(
            [new Battle(first, second, true), new Battle(first, third, false)]));

        Assert.IsEmpty(tournament.GetRounds());
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
        Assert.AreEqual(1, tournament.AddRound([new Battle(first, second, true)]).Number);
    }

    [TestMethod]
    public void InvalidRoundDoesNotConsumeItsSequentialNumber()
    {
        var tournament = new Tournament();
        var first = BattleTests.RegistrationFor(1);
        var second = BattleTests.RegistrationFor(2);
        tournament.Registrations.AddRange([first, second]);

        Assert.ThrowsExactly<ValidationException>(() => tournament.AddRound([]));
        Assert.IsEmpty(tournament.GetRounds());
        Assert.AreEqual(1, tournament.AddRound([new Battle(first, second, true)]).Number);
    }

    [TestMethod]
    public void RoundWithForeignRegistrationLeavesTournamentUnchanged()
    {
        var tournament = new Tournament();
        var first = BattleTests.RegistrationFor(1);
        var second = BattleTests.RegistrationFor(2);
        tournament.Registrations.Add(first);
        var battle = new Battle(first, second, true);

        Assert.ThrowsExactly<ValidationException>(() => tournament.AddRound([battle]));
        Assert.IsEmpty(tournament.GetRounds());

        tournament.Registrations.Add(second);
        Assert.AreEqual(1, tournament.AddRound([battle]).Number);
    }

    [TestMethod]
    public void CancellingTournamentCancelsItsUnresolvedBattles()
    {
        var tournament = new Tournament();
        var registrations = Enumerable.Range(1, 4).Select(id => BattleTests.RegistrationFor(id)).ToList();
        tournament.Registrations.AddRange(registrations);
        var pending = new Battle(registrations[0], registrations[1], true);
        var finished = new Battle(registrations[2], registrations[3], true);
        tournament.AddRound([pending, finished]);
        finished.Resolve(3, "El rival abandonó la batalla.", 32, (winnerElo, loserElo, _) => (winnerElo, loserElo));

        tournament.Cancel();

        Assert.AreEqual(BattleStatus.Cancelled, pending.Status);
        Assert.AreEqual(BattleStatus.Finished, finished.Status);
    }

    [TestMethod]
    public void TournamentOwnsRoundsWithSequentialNumbers()
    {
        var tournament = new Tournament();
        var first = BattleTests.RegistrationFor(1);
        var second = BattleTests.RegistrationFor(2);
        tournament.Registrations.AddRange([first, second]);
        Assert.IsEmpty(tournament.GetRounds());

        var firstRound = tournament.AddRound([new Battle(first, second, true)]);
        var secondRound = tournament.AddRound([new Battle(first, second, false)]);

        Assert.AreEqual(1, firstRound.Number);
        Assert.AreEqual(2, secondRound.Number);
        CollectionAssert.AreEqual(new[] { firstRound, secondRound }, tournament.GetRounds().ToArray());
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<Round>)tournament.GetRounds()).Clear());
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
    }
}