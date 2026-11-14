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
}
