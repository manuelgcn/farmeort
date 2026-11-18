using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class TournamentSuspensionTests
{
    [TestMethod]
    public void SuspendingTournamentInProgressStoresStatusAndReason()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };

        tournament.Suspend("Falla técnica en el servidor");

        Assert.AreEqual(TournamentStatus.Suspended, tournament.Status);
        Assert.AreEqual("Falla técnica en el servidor", tournament.SuspensionReason);
    }

    [TestMethod]
    public void SuspendingOpenTournamentThrows()
    {
        var tournament = new Tournament();

        Assert.ThrowsExactly<TournamentNotInProgressException>(() => tournament.Suspend("Falla técnica en el servidor"));
        Assert.AreEqual(TournamentStatus.Open, tournament.Status);
    }

    [TestMethod]
    public void SuspensionReasonShorterThanTenCharsThrows()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };

        Assert.ThrowsExactly<ValidationException>(() => tournament.Suspend("Falla"));
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
    }

    [TestMethod]
    public void SuspensionReasonLongerThanTwoHundredCharsThrows()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };

        Assert.ThrowsExactly<ValidationException>(() => tournament.Suspend(new string('a', 201)));
    }

    [TestMethod]
    public void MissingSuspensionReasonThrows()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };

        Assert.ThrowsExactly<ValidationException>(() => tournament.Suspend(null));
    }

    [TestMethod]
    public void SuspensionReasonIsTrimmedBeforeCheckingItsLength()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };

        Assert.ThrowsExactly<ValidationException>(() => tournament.Suspend("   Falla     "));
        tournament.Suspend("  Corte de luz en la sede  ");

        Assert.AreEqual("Corte de luz en la sede", tournament.SuspensionReason);
    }

    [TestMethod]
    public void ResumingSuspendedTournamentReturnsItToInProgressWithoutReason()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };
        tournament.Suspend("Falla técnica en el servidor");

        tournament.Resume();

        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        Assert.IsNull(tournament.SuspensionReason);
    }

    [TestMethod]
    public void ResumingTournamentInProgressThrows()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };

        Assert.ThrowsExactly<TournamentNotSuspendedException>(tournament.Resume);
    }

    [TestMethod]
    public void NotSuspendedTournamentAllowsAnOperation()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };

        tournament.EnsureIsNotSuspended("lanzar una skill");
    }

    [TestMethod]
    public void SuspendedTournamentWithoutStoredReasonStillRejectsTheOperation()
    {
        var tournament = new Tournament { Status = TournamentStatus.Suspended };

        var error = Assert.ThrowsExactly<TournamentSuspendedException>(
            () => tournament.EnsureIsNotSuspended("fallar una batalla"));

        Assert.AreEqual(
            "No se puede fallar una batalla mientras el torneo está Suspendido.",
            error.Message);
    }

    [TestMethod]
    public void ReasonEndingInPeriodIsNotDoubledInTheRejection()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };
        tournament.Suspend("Falla técnica del servidor de streaming.");

        var error = Assert.ThrowsExactly<TournamentSuspendedException>(
            () => tournament.EnsureIsNotSuspended("lanzar una skill"));

        Assert.AreEqual(
            "No se puede lanzar una skill mientras el torneo está Suspendido. Motivo: Falla técnica del servidor de streaming.",
            error.Message);
    }

    [TestMethod]
    public void SuspendedTournamentCanBeCancelled()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };
        tournament.Suspend("Falla técnica en el servidor");

        tournament.Cancel();

        Assert.AreEqual(TournamentStatus.Cancelled, tournament.Status);
    }

    [TestMethod]
    public void CancellingSuspendedTournamentClearsTheReason()
    {
        var tournament = new Tournament { Status = TournamentStatus.InProgress };
        tournament.Suspend("Falla técnica en el servidor");

        tournament.Cancel();

        Assert.IsNull(tournament.SuspensionReason);
    }
}