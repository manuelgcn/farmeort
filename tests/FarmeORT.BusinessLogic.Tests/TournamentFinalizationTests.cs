using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class TournamentFinalizationTests
{
    private const int TournamentId = 1;
    private const int OrganizerId = 10;
    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly IRoundService service;

    public TournamentFinalizationTests()
    {
        service = new RoundService(tournaments.Object, Mock.Of<IPairingStrategy>(), Mock.Of<IBattleFactory>());
    }

    [TestMethod]
    public void OpenTournamentCannotBeFinished()
    {
        var tournament = GivenTournament();
        tournament.Status = TournamentStatus.Open;

        Assert.ThrowsExactly<TournamentNotInProgressException>(() => service.Finish(TournamentId, OrganizerId));

        AssertUnchanged(tournament, TournamentStatus.Open);
    }


    [TestMethod]
    public void ForeignOrganizerCannotFinishTournament()
    {
        var tournament = GivenTournament();

        Assert.ThrowsExactly<NotTournamentOrganizerException>(() => service.Finish(TournamentId, 99));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }

    private Tournament GivenTournament()
    {
        var tournament = new Tournament
        {
            Id = TournamentId,
            OrganizerId = OrganizerId,
            Status = TournamentStatus.InProgress,
            ChampionId = 77,
        };
        tournaments.Setup(r => r.GetById(TournamentId)).Returns(tournament);
        return tournament;
    }

    private void AssertUnchanged(Tournament tournament, TournamentStatus status)
    {
        Assert.AreEqual(status, tournament.Status);
        Assert.AreEqual(77, tournament.ChampionId);
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }


    [TestMethod]
    public void UnknownTournamentCannotBeFinished()
    {
        Assert.ThrowsExactly<TournamentNotFoundException>(() => service.Finish(TournamentId, OrganizerId));

        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }
}
