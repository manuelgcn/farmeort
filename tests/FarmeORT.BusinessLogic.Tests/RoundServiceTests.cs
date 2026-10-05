using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class RoundServiceTests
{
    private const int TournamentId = 1;
    private const int OrganizerId = 10;
    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly Mock<IPairingStrategy> pairing = new();
    private readonly Mock<IBattleFactory> factory = new();
    private readonly IRoundService service;

    public RoundServiceTests()
    {
        service = new RoundService(tournaments.Object, pairing.Object, factory.Object);
    }

    [TestMethod]
    public void IncompleteCapacityRejectsWithoutChangingTournament()
    {
        var tournament = GivenTournament();
        tournament.Registrations.Add(RegistrationFor(1));

        Assert.ThrowsExactly<TournamentCapacityNotFilledException>(() => service.Generate(TournamentId, OrganizerId));

        AssertUnchanged(tournament, TournamentStatus.Open);
    }

    private static Registration RegistrationFor(int playerId) =>
        new(new User("Pedro", "Perez", $"player{playerId}@farmeort.uy", $"player{playerId}",
            "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player) { Id = playerId });


    [TestMethod]
    public void FirstRoundRequiresOpenTournament()
    {
        var status = TournamentStatus.InProgress;
        var tournament = GivenTournament();
        tournament.Status = status;

        Assert.ThrowsExactly<TournamentNotOpenException>(() => service.Generate(TournamentId, OrganizerId));

        AssertUnchanged(tournament, status);
    }


    [TestMethod]
    public void ForeignOrganizerThrowsWithoutChangingTournament()
    {
        var tournament = GivenTournament();

        Assert.ThrowsExactly<NotTournamentOrganizerException>(() => service.Generate(TournamentId, 99));

        AssertUnchanged(tournament, TournamentStatus.Open);
    }

    private Tournament GivenTournament()
    {
        var tournament = new Tournament { Id = TournamentId, OrganizerId = OrganizerId, Capacity = 4 };
        tournaments.Setup(r => r.GetById(TournamentId)).Returns(tournament);
        return tournament;
    }

    private void AssertUnchanged(Tournament tournament, TournamentStatus status, params Round[] rounds)
    {
        Assert.AreEqual(status, tournament.Status);
        CollectionAssert.AreEqual(rounds, tournament.GetRounds().ToArray());
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }


    [TestMethod]
    public void UnknownTournamentThrowsWithoutUpdating()
    {
        Assert.ThrowsExactly<TournamentNotFoundException>(() => service.Generate(TournamentId, OrganizerId));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }
}
