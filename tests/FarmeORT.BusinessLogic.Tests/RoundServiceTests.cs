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

    private static User Organizer(int id) => new("Ada", "Organizer", "ada@test.local", "Ada", "hash", new DateTime(1990, 1, 1), Role.Organizer) { Id = id };

    public RoundServiceTests()
    {
        service = new RoundService(tournaments.Object, pairing.Object, factory.Object, new TournamentTestTransactions(), Mock.Of<IAuditLogger>());
    }

    [TestMethod]
    public void OneRemainingParticipantRejectsBeforePairingWithoutChanges()
    {
        var tournament = GivenFullTournament();
        var previous = tournament.Start([BattleWithStatus(
            tournament.Registrations[0], tournament.Registrations[1], BattleStatus.Finished)]);
        foreach (var registration in tournament.Registrations.Skip(1))
        {
            registration.Eliminate();
        }
        UseBlockTwoComponents();

        var exception = Assert.Throws<BusinessRuleException>(() => service.Generate(TournamentId, Organizer(OrganizerId)));

        Assert.AreEqual("Se necesitan al menos dos inscripciones Aceptadas para generar una ronda.", exception.Message);
        AssertUnchanged(tournament, TournamentStatus.InProgress, previous);
        pairing.Verify(p => p.Pair(It.IsAny<IEnumerable<Registration>>()), Times.Never);
    }

    [TestMethod]
    public void InactiveRegistrationsDoNotFillFirstRoundCapacity()
    {
        var tournament = GivenFullTournament();
        tournament.Registrations[2].Eliminate();
        tournament.Registrations[3].Cancel();

        Assert.ThrowsExactly<TournamentCapacityNotFilledException>(() => service.Generate(TournamentId, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.Open);
        pairing.Verify(p => p.Pair(It.IsAny<IEnumerable<Registration>>()), Times.Never);
    }


    [TestMethod]
    public void ForeignBattleParticipantLeavesTournamentUnchanged()
    {
        var tournament = GivenFullTournament();
        UseBlockTwoComponents();
        factory.Setup(f => f.Create(It.IsAny<Registration>(), It.IsAny<Registration>()))
            .Returns(new Battle(tournament.Registrations[0], RegistrationFor(99), true));
        pairing.Setup(p => p.Pair(It.IsAny<IEnumerable<Registration>>()))
            .Returns([(tournament.Registrations[0], tournament.Registrations[1])]);

        Assert.ThrowsExactly<ValidationException>(() => service.Generate(TournamentId, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.Open);
    }


    [TestMethod]
    public void FactoryFailureAfterCreatingOneBattleLeavesTournamentUnchanged()
    {
        var tournament = GivenFullTournament();
        var registrations = tournament.Registrations;
        pairing.Setup(p => p.Pair(It.IsAny<IEnumerable<Registration>>()))
            .Returns([(registrations[0], registrations[1]), (registrations[2], registrations[3])]);
        factory.Setup(f => f.Create(registrations[0], registrations[1]))
            .Returns(new Battle(registrations[0], registrations[1], true));
        factory.Setup(f => f.Create(registrations[2], registrations[3]))
            .Throws(new ValidationException("No se pudo crear la batalla."));

        Assert.ThrowsExactly<ValidationException>(() => service.Generate(TournamentId, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.Open);
        factory.Verify(f => f.Create(registrations[0], registrations[1]), Times.Once);
    }


    [TestMethod]
    public void RepeatedPlayerInGeneratedBattlesRejectsBeforeStartingTournament()
    {
        var tournament = GivenFullTournament();
        var registrations = tournament.Registrations;
        UseBlockTwoComponents();
        pairing.Setup(p => p.Pair(It.IsAny<IEnumerable<Registration>>()))
            .Returns([(registrations[0], registrations[1]), (registrations[0], registrations[2])]);

        Assert.ThrowsExactly<RoundParticipantRepeatedException>(() => service.Generate(TournamentId, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.Open);
    }


    [TestMethod]
    public void InArbitrationBattleBlocksGenerationWithoutChanges()
    {
        var tournament = GivenFullTournament();
        var previous = tournament.Start([BattleWithStatus(
            tournament.Registrations[0], tournament.Registrations[1], BattleStatus.InArbitration)]);
        UseBlockTwoComponents();

        Assert.ThrowsExactly<TournamentHasUnresolvedBattlesException>(() => service.Generate(TournamentId, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.InProgress, previous);
        pairing.Verify(p => p.Pair(It.IsAny<IEnumerable<Registration>>()), Times.Never);
    }


    [TestMethod]
    public void PendingBattleInEarlierRoundBlocksGenerationWithoutChanges()
    {
        var tournament = GivenFullTournament();
        var registrations = tournament.Registrations;
        var earlier = tournament.Start([new Battle(registrations[0], registrations[1], true)]);
        var latest = tournament.AddRound([BattleWithStatus(registrations[2], registrations[3], BattleStatus.Finished)]);
        UseBlockTwoComponents();

        Assert.ThrowsExactly<TournamentHasUnresolvedBattlesException>(() => service.Generate(TournamentId, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.InProgress, earlier, latest);
        pairing.Verify(p => p.Pair(It.IsAny<IEnumerable<Registration>>()), Times.Never);
        factory.Verify(f => f.Create(It.IsAny<Registration>(), It.IsAny<Registration>()), Times.Never);
    }


    [TestMethod]
    public void SubsequentRoundExcludesInactiveRegistrationsAndGetsNextNumber()
    {
        var tournament = GivenFullTournament();
        var registrations = tournament.Registrations;
        var finished = BattleWithStatus(registrations[0], registrations[1], BattleStatus.Finished);
        var cancelled = BattleWithStatus(registrations[2], registrations[3], BattleStatus.Cancelled);
        var previous = tournament.Start([finished, cancelled]);
        registrations[1].Eliminate();
        registrations[3].Cancel();
        UseBlockTwoComponents();

        var round = service.Generate(TournamentId, Organizer(OrganizerId));

        Assert.AreEqual(2, round.Number);
        CollectionAssert.AreEqual(new[] { previous, round }, tournament.GetRounds().ToArray());
        CollectionAssert.AreEquivalent(new[] { registrations[0], registrations[2] },
            round.Battles.Single().Participants.Select(p => p.Registration).ToArray());
        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        pairing.Verify(p => p.Pair(It.Is<IEnumerable<Registration>>(r =>
            r.SequenceEqual(new[] { registrations[0], registrations[2] }))), Times.Once);
        factory.Verify(f => f.Create(It.IsAny<Registration>(), It.IsAny<Registration>()), Times.Once);
        tournaments.Verify(r => r.Update(tournament), Times.Once);
    }

    private static Battle BattleWithStatus(Registration first, Registration second, BattleStatus status)
    {
        var battle = new Battle(first, second, true);
        // Los cambios de estado de Battle se implementan en otro bloque; solo se prepara el estado persistido.
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, status);
        return battle;
    }


    [TestMethod]
    [DataRow(TournamentStatus.Open)]
    [DataRow(TournamentStatus.Cancelled)]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Suspended)]
    public void SubsequentRoundRequiresInProgressTournament(TournamentStatus status)
    {
        var tournament = GivenFullTournament();
        var previous = tournament.AddRound([new Battle(tournament.Registrations[0], tournament.Registrations[1], true)]);
        tournament.Status = status;
        UseBlockTwoComponents();

        Assert.ThrowsExactly<TournamentNotInProgressException>(() => service.Generate(TournamentId, Organizer(OrganizerId)));

        AssertUnchanged(tournament, status, previous);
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

        var round = service.Generate(TournamentId, Organizer(OrganizerId));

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

        var round = service.Generate(TournamentId, Organizer(OrganizerId));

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

        Assert.ThrowsExactly<TournamentCapacityNotFilledException>(() => service.Generate(TournamentId, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.Open);
    }

    private static Registration RegistrationFor(int playerId) =>
        new(new User("Pedro", "Perez", $"player{playerId}@farmeort.uy", $"player{playerId}",
            "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player)
        { Id = playerId });


    [TestMethod]
    [DataRow(TournamentStatus.InProgress)]
    [DataRow(TournamentStatus.Cancelled)]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Suspended)]
    public void FirstRoundRequiresOpenTournament(TournamentStatus status)
    {
        var tournament = GivenTournament();
        tournament.Status = status;

        Assert.ThrowsExactly<TournamentNotOpenException>(() => service.Generate(TournamentId, Organizer(OrganizerId)));

        AssertUnchanged(tournament, status);
    }


    [TestMethod]
    public void ForeignOrganizerThrowsWithoutChangingTournament()
    {
        var tournament = GivenTournament();

        Assert.ThrowsExactly<NotTournamentOrganizerException>(() => service.Generate(TournamentId, Organizer(99)));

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
        Assert.ThrowsExactly<TournamentNotFoundException>(() => service.Generate(TournamentId, Organizer(OrganizerId)));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }
}