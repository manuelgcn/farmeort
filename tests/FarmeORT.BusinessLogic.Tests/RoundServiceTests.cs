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
    public void SubsequentRoundRequiresInProgressTournament()
    {
        var tournament = GivenFullTournament();
        var previous = tournament.AddRound([new Battle(tournament.Registrations[0], tournament.Registrations[1], true)]);
        UseBlockTwoComponents();

        Assert.ThrowsExactly<TournamentNotInProgressException>(() => service.Generate(TournamentId, OrganizerId));

        AssertUnchanged(tournament, TournamentStatus.Open, previous);
    }


    [TestMethod]
    public void FirstRoundPairsOnlyAcceptedRegistrations()
    {
        var tournament = GivenFullTournament();
        var accepted = tournament.Registrations.ToArray();
        var cancelled = RegistrationFor(5);
        cancelled.Cancel();
        var eliminated = RegistrationFor(6);
        eliminated.Eliminate();
        tournament.Registrations.AddRange([cancelled, eliminated]);
        UseBlockTwoComponents();

        var round = service.Generate(TournamentId, OrganizerId);

        pairing.Verify(p => p.Pair(It.Is<IEnumerable<Registration>>(r => r.SequenceEqual(accepted))), Times.Once);
        CollectionAssert.AreEquivalent(accepted,
            round.Battles.SelectMany(b => b.Participants).Select(p => p.Registration).ToArray());
    }

    private void UseBlockTwoComponents()
    {
        pairing.Setup(p => p.Pair(It.IsAny<IEnumerable<Registration>>()))
            .Returns((IEnumerable<Registration> registrations) => new EloPairingStrategy().Pair(registrations));
        var battleFactory = new BattleFactory(Mock.Of<IRandomChoice>());
        factory.Setup(f => f.Create(It.IsAny<Registration>(), It.IsAny<Registration>()))
            .Returns((Registration first, Registration second) => battleFactory.Create(first, second));
    }


    [TestMethod]
    public void FirstRoundCreatesFactoryBattlesStartsTournamentAndUpdatesOnce()
    {
        var tournament = GivenFullTournament();
        var registrations = tournament.Registrations.ToArray();
        var first = new Battle(registrations[0], registrations[3], true);
        var second = new Battle(registrations[1], registrations[2], false);
        pairing.Setup(p => p.Pair(It.IsAny<IEnumerable<Registration>>()))
            .Returns([(registrations[0], registrations[3]), (registrations[1], registrations[2])]);
        factory.Setup(f => f.Create(registrations[0], registrations[3])).Returns(first);
        factory.Setup(f => f.Create(registrations[1], registrations[2])).Returns(second);

        var round = service.Generate(TournamentId, OrganizerId);

        Assert.AreEqual(1, round.Number);
        CollectionAssert.AreEqual(new[] { first, second }, round.Battles.ToArray());
        Assert.AreSame(round, tournament.GetRounds().Single());
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        pairing.Verify(p => p.Pair(It.Is<IEnumerable<Registration>>(r => r.SequenceEqual(registrations))), Times.Once);
        factory.Verify(f => f.Create(registrations[0], registrations[3]), Times.Once);
        factory.Verify(f => f.Create(registrations[1], registrations[2]), Times.Once);
        tournaments.Verify(r => r.Update(tournament), Times.Once);
    }

    private Tournament GivenFullTournament()
    {
        var tournament = GivenTournament();
        tournament.Registrations.AddRange(Enumerable.Range(1, 4).Select(RegistrationFor));
        return tournament;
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
