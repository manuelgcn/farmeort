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
    private readonly ITournamentService service;

    public TournamentFinalizationTests()
    {
        service = new TournamentService(tournaments.Object, Mock.Of<IUserRepository>(), Mock.Of<ISkillRepository>(), Mock.Of<IPlayerSkillRepository>(), Mock.Of<IEloRuleRepository>(), new TournamentTestTransactions(), Mock.Of<IAuditLogger>());
    }

    [TestMethod]
    public void FinalizationAuditsTransitionWithOrganizerAfterSelectingChampion()
    {
        var tournament = GivenTournament();
        tournament.Registrations.Add(RegistrationFor(42));
        var actor = Organizer(OrganizerId);
        var audit = new Mock<IAuditLogger>();
        var auditedService = new TournamentService(tournaments.Object, Mock.Of<IUserRepository>(),
            Mock.Of<ISkillRepository>(), Mock.Of<IPlayerSkillRepository>(), Mock.Of<IEloRuleRepository>(),
            new TournamentTestTransactions(), audit.Object);

        var result = auditedService.SetStatus(TournamentId, TournamentStatus.Finished, actor);

        Assert.AreEqual(42, result.ChampionId);
        audit.Verify(l => l.Record(AuditEntityType.Tournament, TournamentId,
            "Se cambió el estado del torneo: En curso → Finalizado.", actor), Times.Once);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void CancelledTournamentCannotBeFinished()
    {
        var tournament = GivenTournament();
        tournament.Status = TournamentStatus.Cancelled;
        tournament.Registrations.Add(RegistrationFor(42));

        Assert.ThrowsExactly<TournamentNotInProgressException>(() => service.SetStatus(TournamentId, TournamentStatus.Finished, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.Cancelled);
    }


    [TestMethod]
    public void SuspendedTournamentCannotBeFinished()
    {
        var tournament = GivenTournament();
        tournament.Suspend("Falla técnica");
        tournament.Registrations.Add(RegistrationFor(42));

        Assert.ThrowsExactly<TournamentNotInProgressException>(() => service.SetStatus(TournamentId, TournamentStatus.Finished, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.Suspended);
    }

    [TestMethod]
    public void FinishedTournamentCannotBeFinishedAgain()
    {
        var tournament = GivenTournament();
        tournament.Status = TournamentStatus.Finished;
        tournament.Registrations.Add(RegistrationFor(42));

        Assert.ThrowsExactly<TournamentNotInProgressException>(() => service.SetStatus(TournamentId, TournamentStatus.Finished, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.Finished);
    }


    [TestMethod]
    public void SoleAcceptedPlayerBecomesChampionAndTournamentIsSavedOnce()
    {
        var tournament = GivenTournament();
        tournament.ChampionId = null;
        var champion = RegistrationFor(42);
        champion.Id = 123;
        var eliminated = RegistrationFor(1);
        eliminated.Eliminate();
        var cancelled = RegistrationFor(2);
        cancelled.Cancel();
        tournament.Registrations.AddRange([cancelled, eliminated, champion]);
        var firstRound = tournament.AddRound([BattleWithStatus(champion, cancelled, BattleStatus.Cancelled)]);
        var lastRound = tournament.AddRound([BattleWithStatus(champion, eliminated, BattleStatus.Finished)]);
        tournaments.Setup(r => r.Update(tournament)).Callback<Tournament>(saved =>
        {
            Assert.AreEqual(TournamentStatus.Finished, saved.Status);
            Assert.AreEqual(champion.Player.Id, saved.ChampionId);
        });

        service.SetStatus(TournamentId, TournamentStatus.Finished, Organizer(OrganizerId));

        Assert.AreEqual(TournamentStatus.Finished, tournament.Status);
        Assert.AreEqual(42, tournament.ChampionId);
        CollectionAssert.AreEqual(new[] { firstRound, lastRound }, tournament.GetRounds().ToArray());
        Assert.AreEqual(RegistrationStatus.Accepted, champion.Status);
        Assert.AreEqual(RegistrationStatus.Eliminated, eliminated.Status);
        Assert.AreEqual(RegistrationStatus.Cancelled, cancelled.Status);
        tournaments.Verify(r => r.Update(tournament), Times.Once);
    }


    [TestMethod]
    public void NoAcceptedRegistrationPreventsFinalization()
    {
        var tournament = GivenTournament();
        var eliminated = RegistrationFor(1);
        eliminated.Eliminate();
        var cancelled = RegistrationFor(2);
        cancelled.Cancel();
        tournament.Registrations.AddRange([eliminated, cancelled]);

        Assert.Throws<BusinessRuleException>(() => service.SetStatus(TournamentId, TournamentStatus.Finished, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }


    [TestMethod]
    public void MultipleAcceptedRegistrationsRequireMoreRounds()
    {
        var tournament = GivenTournament();
        tournament.Registrations.AddRange([RegistrationFor(1), RegistrationFor(2)]);

        var exception = Assert.Throws<BusinessRuleException>(() => service.SetStatus(TournamentId, TournamentStatus.Finished, Organizer(OrganizerId)));

        StringAssert.Contains(exception.Message, "rondas");
        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }


    [TestMethod]
    public void InArbitrationBattlePreventsFinalization()
    {
        var tournament = GivenTournament();
        var first = RegistrationFor(1);
        var second = RegistrationFor(2);
        second.Eliminate();
        tournament.Registrations.AddRange([first, second]);
        tournament.AddRound([BattleWithStatus(first, second, BattleStatus.InArbitration)]);

        Assert.ThrowsExactly<TournamentHasUnresolvedBattlesException>(() => service.SetStatus(TournamentId, TournamentStatus.Finished, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }


    [TestMethod]
    public void PendingBattleInEarlierRoundPreventsFinalization()
    {
        var tournament = GivenTournament();
        var first = RegistrationFor(1);
        var second = RegistrationFor(2);
        second.Eliminate();
        tournament.Registrations.AddRange([first, second]);
        tournament.AddRound([new Battle(first, second, true)]);
        tournament.AddRound([BattleWithStatus(first, second, BattleStatus.Finished)]);

        Assert.ThrowsExactly<TournamentHasUnresolvedBattlesException>(() => service.SetStatus(TournamentId, TournamentStatus.Finished, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }

    private static Registration RegistrationFor(int playerId) =>
        new(new User("Pedro", "Perez", $"player{playerId}@farmeort.uy", $"player{playerId}",
            "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player)
        { Id = playerId });

    private static Battle BattleWithStatus(Registration first, Registration second, BattleStatus status)
    {
        var battle = new Battle(first, second, true);
        // Solo prepara estados existentes; su transición pertenece a las historias de batallas.
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, status);
        return battle;
    }


    [TestMethod]
    public void OpenTournamentCannotBeFinished()
    {
        var tournament = GivenTournament();
        tournament.Status = TournamentStatus.Open;

        Assert.ThrowsExactly<TournamentNotInProgressException>(() => service.SetStatus(TournamentId, TournamentStatus.Finished, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.Open);
    }


    [TestMethod]
    public void ForeignOrganizerCannotFinishTournament()
    {
        var tournament = GivenTournament();

        Assert.ThrowsExactly<NotTournamentOrganizerException>(() => service.SetStatus(TournamentId, TournamentStatus.Finished, Organizer(99)));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }

    [TestMethod]
    public void UnknownStatusIsRejectedWithoutFinishingTheTournament()
    {
        var tournament = GivenTournament();
        tournament.Registrations.Add(RegistrationFor(42));

        Assert.ThrowsExactly<ValidationException>(
            () => service.SetStatus(TournamentId, (TournamentStatus)999, Organizer(OrganizerId)));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }

    private static User Organizer(int id) =>
        new("Pedro", "Perez", "organizer@farmeort.uy", "organizer", "PepePassword#12345",
            new DateTime(2000, 1, 1), Role.Organizer)
        { Id = id };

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
        Assert.ThrowsExactly<TournamentNotFoundException>(() => service.SetStatus(TournamentId, TournamentStatus.Finished, Organizer(OrganizerId)));

        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }
}