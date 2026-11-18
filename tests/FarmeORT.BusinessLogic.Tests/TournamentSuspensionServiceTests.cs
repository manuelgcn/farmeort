using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class TournamentSuspensionServiceTests
{
    private const int TournamentId = 1;
    private const int OrganizerId = 10;
    private const string Reason = "Falla técnica en el servidor";

    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly Mock<IAuditLogger> audit = new();
    private readonly ITournamentService service;

    public TournamentSuspensionServiceTests()
    {
        service = new TournamentService(tournaments.Object, Mock.Of<IUserRepository>(), Mock.Of<ISkillRepository>(),
            Mock.Of<IPlayerSkillRepository>(), Mock.Of<IEloRuleRepository>(), new TournamentTestTransactions(), audit.Object);
    }

    [TestMethod]
    public void OwnerSuspendsTournamentAndAuditsTheReason()
    {
        var tournament = GivenTournament(TournamentStatus.InProgress);
        var actor = User(OrganizerId, Role.Organizer);

        var result = service.SetStatus(TournamentId, TournamentStatus.Suspended, actor, Reason);

        Assert.AreSame(tournament, result);
        Assert.AreEqual(TournamentStatus.Suspended, tournament.Status);
        Assert.AreEqual(Reason, tournament.SuspensionReason);
        tournaments.Verify(r => r.Update(tournament), Times.Once);
        audit.Verify(l => l.Record(AuditEntityType.Tournament, TournamentId,
            $"Se cambió el estado del torneo: En curso → Suspendido. Motivo: {Reason}.", actor), Times.Once);
    }

    [TestMethod]
    public void ReasonEndingInPeriodIsNotDoubledInTheAudit()
    {
        GivenTournament(TournamentStatus.InProgress);
        var actor = User(OrganizerId, Role.Organizer);

        service.SetStatus(TournamentId, TournamentStatus.Suspended, actor, "Falla técnica del servidor de streaming.");

        audit.Verify(l => l.Record(AuditEntityType.Tournament, TournamentId,
            "Se cambió el estado del torneo: En curso → Suspendido. Motivo: Falla técnica del servidor de streaming.", actor),
            Times.Once);
    }

    [TestMethod]
    public void ForeignOrganizerCannotSuspendTournament()
    {
        var tournament = GivenTournament(TournamentStatus.InProgress);

        Assert.ThrowsExactly<NotTournamentOrganizerException>(
            () => service.SetStatus(TournamentId, TournamentStatus.Suspended, User(99, Role.Organizer), Reason));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }

    [TestMethod]
    public void AdministratorCannotSuspendTournament()
    {
        var tournament = GivenTournament(TournamentStatus.InProgress);

        Assert.ThrowsExactly<ForbiddenException>(
            () => service.SetStatus(TournamentId, TournamentStatus.Suspended, User(OrganizerId, Role.Administrator), Reason));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }

    [TestMethod]
    public void InvalidReasonLeavesTournamentInProgress()
    {
        var tournament = GivenTournament(TournamentStatus.InProgress);

        Assert.ThrowsExactly<ValidationException>(
            () => service.SetStatus(TournamentId, TournamentStatus.Suspended, User(OrganizerId, Role.Organizer), "Falla"));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }

    [TestMethod]
    public void OpenTournamentCannotBeSuspended()
    {
        var tournament = GivenTournament(TournamentStatus.Open);

        Assert.ThrowsExactly<TournamentNotInProgressException>(
            () => service.SetStatus(TournamentId, TournamentStatus.Suspended, User(OrganizerId, Role.Organizer), Reason));

        AssertUnchanged(tournament, TournamentStatus.Open);
    }

    [TestMethod]
    public void OwnerResumesSuspendedTournamentAndAuditsIt()
    {
        var tournament = GivenTournament(TournamentStatus.InProgress);
        tournament.Suspend(Reason);
        var actor = User(OrganizerId, Role.Organizer);

        service.SetStatus(TournamentId, TournamentStatus.InProgress, actor);

        Assert.AreEqual(TournamentStatus.InProgress, tournament.Status);
        tournaments.Verify(r => r.Update(tournament), Times.Once);
        audit.Verify(l => l.Record(AuditEntityType.Tournament, TournamentId,
            "Se cambió el estado del torneo: Suspendido → En curso.", actor), Times.Once);
    }

    [TestMethod]
    public void TournamentInProgressCannotBeResumed()
    {
        var tournament = GivenTournament(TournamentStatus.InProgress);

        Assert.ThrowsExactly<TournamentNotSuspendedException>(
            () => service.SetStatus(TournamentId, TournamentStatus.InProgress, User(OrganizerId, Role.Organizer)));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }

    [TestMethod]
    public void AdministratorCancelsSuspendedTournamentWithoutRepeatingTheReason()
    {
        var tournament = GivenTournament(TournamentStatus.InProgress);
        tournament.Suspend(Reason);
        var actor = User(1, Role.Administrator);

        service.SetStatus(TournamentId, TournamentStatus.Cancelled, actor);

        Assert.AreEqual(TournamentStatus.Cancelled, tournament.Status);
        audit.Verify(l => l.Record(AuditEntityType.Tournament, TournamentId,
            "Se cambió el estado del torneo: Suspendido → Cancelado.", actor), Times.Once);
    }

    [TestMethod]
    public void OrganizerCannotCancelSuspendedTournament()
    {
        var tournament = GivenTournament(TournamentStatus.InProgress);
        tournament.Suspend(Reason);

        Assert.ThrowsExactly<ForbiddenException>(
            () => service.SetStatus(TournamentId, TournamentStatus.Cancelled, User(OrganizerId, Role.Organizer)));

        Assert.AreEqual(TournamentStatus.Suspended, tournament.Status);
        audit.VerifyNoOtherCalls();
    }

    private void AssertUnchanged(Tournament tournament, TournamentStatus status)
    {
        Assert.AreEqual(status, tournament.Status);
        Assert.IsNull(tournament.SuspensionReason);
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    private static User User(int id, Role role) =>
        new("Pedro", "Perez", "organizer@farmeort.uy", "organizer", "PepePassword#12345",
            new DateTime(2000, 1, 1), role)
        { Id = id };

    private Tournament GivenTournament(TournamentStatus status)
    {
        var tournament = new Tournament { Id = TournamentId, OrganizerId = OrganizerId, Status = status };
        tournaments.Setup(r => r.GetById(TournamentId)).Returns(tournament);
        return tournament;
    }
}