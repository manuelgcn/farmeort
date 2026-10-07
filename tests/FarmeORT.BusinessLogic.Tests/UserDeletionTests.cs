using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class UserDeletionTests
{
    private Mock<IUserRepository> users = null!;
    private Mock<IBattleRepository> battles = null!;
    private Mock<ITournamentRepository> tournaments = null!;
    private Mock<ISessionRepository> sessions = null!;
    private IUserService service = null!;
    private User target = null!;
    private User admin = null!;

    [TestInitialize]
    public void Initialize()
    {
        users = new(MockBehavior.Strict);
        battles = new(MockBehavior.Strict);
        tournaments = new(MockBehavior.Strict);
        sessions = new(MockBehavior.Strict);
        target = CreateUser(7, Role.Organizer);
        admin = CreateUser(1, Role.Administrator);
        users.Setup(r => r.GetById(7)).Returns(target);
        service = new UserService(users.Object, battles.Object, tournaments.Object, sessions.Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());
    }

    [TestMethod]
    public void EligibleUserRemovesExactStoredInstanceOnce()
    {
        AllowQueries([]);
        AllowRemoval();
        service.Delete(admin, 7);
        VerifyCalls(true, true, true);
    }

    [TestMethod]
    public void MissingTargetStopsBeforeRelationshipQueries()
    {
        users.Setup(r => r.GetById(7)).Returns((User?)null);
        Assert.ThrowsExactly<UserNotFoundException>(() => service.Delete(admin, 7));
        VerifyCalls(false, false, false);
    }

    [TestMethod]
    public void SameIdOnDifferentInstancesRejectsSelfDeletionBeforeQueries()
    {
        admin.Id = target.Id;
        Assert.AreNotSame(admin, target);
        var error = Assert.ThrowsExactly<SelfDeletionException>(() => service.Delete(admin, 7));
        Assert.AreEqual("No puede eliminarse a sí mismo.", error.Message);
        VerifyCalls(false, false, false);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void UnresolvedBattleWinsBeforeActiveTournamentQuery(bool activeTournament)
    {
        battles.Setup(r => r.HasUnresolvedBattles(7)).Returns(true);
        if (activeTournament)
        {
            tournaments.Setup(r => r.GetAll()).Returns([new Tournament { OrganizerId = 7, Status = TournamentStatus.Open }]);
        }
        var error = Assert.ThrowsExactly<UserHasUnresolvedBattlesException>(() => service.Delete(admin, 7));
        Assert.AreEqual("No se puede eliminar el usuario porque tiene batallas sin resolver.", error.Message);
        VerifyCalls(true, false, false);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Open, Role.Organizer)]
    [DataRow(TournamentStatus.InProgress, Role.Organizer)]
    [DataRow(TournamentStatus.Open, Role.Player)]
    [DataRow(TournamentStatus.InProgress, Role.Administrator)]
    public void ActiveOrganizedTournamentBlocksRegardlessOfCurrentRole(TournamentStatus status, Role role)
    {
        target.Role = role;
        AllowQueries([new Tournament { OrganizerId = 7, Status = status }]);
        var error = Assert.ThrowsExactly<UserOrganizesActiveTournamentException>(() => service.Delete(admin, 7));
        Assert.AreEqual("El usuario organiza un torneo no finalizado ni cancelado.", error.Message);
        VerifyCalls(true, true, false);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Finished, 7)]
    [DataRow(TournamentStatus.Cancelled, 7)]
    [DataRow(TournamentStatus.Open, 8)]
    [DataRow(TournamentStatus.InProgress, 8)]
    public void ClosedOrUnrelatedTournamentAllowsDeletion(TournamentStatus status, int organizerId)
    {
        AllowQueries([new Tournament { OrganizerId = organizerId, Status = status }]);
        AllowRemoval();
        service.Delete(admin, 7);
        VerifyCalls(true, true, true);
    }

    private void AllowQueries(IEnumerable<Tournament> stored)
    {
        battles.Setup(r => r.HasUnresolvedBattles(7)).Returns(false);
        tournaments.Setup(r => r.GetAll()).Returns(stored);
    }

    private void AllowRemoval()
    {
        users.Setup(r => r.Remove(It.Is<User>(u => ReferenceEquals(u, target))));
        sessions.Setup(r => r.RemoveByUserId(target.Id));
    }

    private void VerifyCalls(bool queryBattles, bool queryTournaments, bool removed)
    {
        users.Verify(r => r.GetById(7), Times.Once);
        battles.Verify(r => r.HasUnresolvedBattles(7), queryBattles ? Times.Once() : Times.Never());
        tournaments.Verify(r => r.GetAll(), queryTournaments ? Times.Once() : Times.Never());
        users.Verify(r => r.Remove(It.Is<User>(u => ReferenceEquals(u, target))), removed ? Times.Once() : Times.Never());
        if (!removed)
        {
            users.Verify(r => r.Remove(It.IsAny<User>()), Times.Never);
        }
        users.VerifyNoOtherCalls();
        battles.VerifyNoOtherCalls();
        tournaments.VerifyNoOtherCalls();
        sessions.Verify(r => r.RemoveByUserId(target.Id), removed ? Times.Once() : Times.Never());
        sessions.VerifyNoOtherCalls();
    }

    private static User CreateUser(int id, Role role) => new("Juan", "Perez", "juan@example.com", "Juan123",
        "ValidPassword#123", new DateTime(2000, 1, 1), role)
    { Id = id };
}