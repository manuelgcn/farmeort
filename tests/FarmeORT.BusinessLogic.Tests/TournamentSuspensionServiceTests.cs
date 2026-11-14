using FarmeORT.Domain;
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
