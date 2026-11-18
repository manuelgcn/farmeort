using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class UserCommitmentTests
{
    private readonly Mock<IUserRepository> users = new(MockBehavior.Strict);
    private readonly Mock<IBattleRepository> battles = new(MockBehavior.Strict);
    private readonly Mock<ITournamentRepository> tournaments = new(MockBehavior.Strict);
    private readonly Mock<ISessionRepository> sessions = new(MockBehavior.Strict);
    private readonly User target = NewUser(7);
    private readonly User admin = NewUser(1);

    [TestMethod]
    [DataRow(false, false, TournamentStatus.Open)]
    [DataRow(false, false, TournamentStatus.InProgress)]
    [DataRow(false, false, TournamentStatus.Suspended)]
    [DataRow(false, true, TournamentStatus.Open)]
    [DataRow(false, true, TournamentStatus.InProgress)]
    [DataRow(false, true, TournamentStatus.Suspended)]
    [DataRow(true, false, TournamentStatus.Open)]
    [DataRow(true, false, TournamentStatus.InProgress)]
    [DataRow(true, false, TournamentStatus.Suspended)]
    [DataRow(true, true, TournamentStatus.Open)]
    [DataRow(true, true, TournamentStatus.InProgress)]
    [DataRow(true, true, TournamentStatus.Suspended)]
    public void ActiveCommitmentsBlockDeleteAndRoleChangeWithoutMutation(bool delete, bool organizer, TournamentStatus status)
    {
        var tournament = new Tournament { OrganizerId = organizer ? 7 : 99, Status = status };
        if (!organizer)
        {
            // A different instance with the same id must also block.
            tournament.Registrations.Add(new Registration(NewUser(7)));
        }
        var service = Prepare(delete, [tournament]);
        var before = (target.Name, target.Role, target.Elo, target.IsDeleted);

        var error = Assert.Throws<BusinessRuleException>(() => Act(service, delete));

        Assert.AreEqual(organizer ? typeof(UserOrganizesActiveTournamentException) : typeof(UserHasActiveRegistrationException), error.GetType());
        Assert.AreEqual(before, (target.Name, target.Role, target.Elo, target.IsDeleted));
        users.Verify(r => r.Remove(It.IsAny<User>()), Times.Never);
        users.Verify(r => r.Update(It.IsAny<User>()), Times.Never);
        sessions.Verify(r => r.RemoveByUserId(It.IsAny<int>()), Times.Never);
        battles.Verify(r => r.HasUnresolvedBattles(7), delete ? Times.Once() : Times.Never());
        tournaments.Verify(r => r.GetAll(), Times.Once);
    }

    [TestMethod]
    [DataRow(false, TournamentStatus.Finished, RegistrationStatus.Accepted, 7)]
    [DataRow(false, TournamentStatus.Cancelled, RegistrationStatus.Accepted, 7)]
    [DataRow(true, TournamentStatus.Finished, RegistrationStatus.Accepted, 7)]
    [DataRow(true, TournamentStatus.Cancelled, RegistrationStatus.Accepted, 7)]
    [DataRow(false, TournamentStatus.Open, RegistrationStatus.Cancelled, 7)]
    [DataRow(false, TournamentStatus.InProgress, RegistrationStatus.Eliminated, 7)]
    [DataRow(true, TournamentStatus.Open, RegistrationStatus.Cancelled, 7)]
    [DataRow(true, TournamentStatus.InProgress, RegistrationStatus.Eliminated, 7)]
    [DataRow(false, TournamentStatus.Open, RegistrationStatus.Accepted, 8)]
    [DataRow(true, TournamentStatus.InProgress, RegistrationStatus.Accepted, 8)]
    public void InactiveOrUnrelatedCommitmentsAllowOperation(bool delete, TournamentStatus status, RegistrationStatus registrationStatus, int playerId)
    {
        var registration = new Registration(NewUser(playerId));
        if (registrationStatus == RegistrationStatus.Cancelled) registration.Cancel();
        if (registrationStatus == RegistrationStatus.Eliminated) registration.Eliminate();
        var tournament = new Tournament { OrganizerId = 99, Status = status };
        tournament.Registrations.Add(registration);
        var service = Prepare(delete, [tournament]);
        if (delete)
        {
            users.Setup(r => r.Remove(target));
            sessions.Setup(r => r.RemoveByUserId(7));
        }
        else
        {
            users.Setup(r => r.Update(target));
        }

        Act(service, delete);

        users.Verify(r => r.Remove(target), delete ? Times.Once() : Times.Never());
        users.Verify(r => r.Update(target), delete ? Times.Never() : Times.Once());
        sessions.Verify(r => r.RemoveByUserId(7), delete ? Times.Once() : Times.Never());
        Assert.AreEqual(1537, target.Elo);
    }

    [TestMethod]
    public void UnchangedRoleDoesNotQueryCommitmentsOrBattles()
    {
        var service = Prepare(false, []);
        users.Setup(r => r.Update(target));

        service.Update(admin, 7, Changes() with { Role = target.Role });

        tournaments.Verify(r => r.GetAll(), Times.Never);
        battles.Verify(r => r.HasUnresolvedBattles(It.IsAny<int>()), Times.Never);
        sessions.Verify(r => r.RemoveByUserId(It.IsAny<int>()), Times.Never);
        users.Verify(r => r.Update(target), Times.Once);
    }

    private UserService Prepare(bool delete, IEnumerable<Tournament> stored)
    {
        users.Setup(r => r.GetById(7)).Returns(target);
        tournaments.Setup(r => r.GetAll()).Returns(stored);
        if (delete) battles.Setup(r => r.HasUnresolvedBattles(7)).Returns(false);
        else
        {
            users.Setup(r => r.ExistsByEmail(target.Email, 7)).Returns(false);
            users.Setup(r => r.ExistsByNickname(target.Nickname, 7)).Returns(false);
            battles.Setup(r => r.HasUnresolvedBattles(7)).Returns(true);
        }
        return new UserService(users.Object, battles.Object, tournaments.Object, sessions.Object, new FarmeORT.BusinessLogic.IdentityPasswordHasher());
    }

    private void Act(UserService service, bool delete)
    {
        if (delete) service.Delete(admin, 7);
        else service.Update(admin, 7, Changes());
    }

    private UserUpdate Changes() => new("Updated", target.LastName, target.Email, target.Nickname, null, target.BirthDate, Role.Organizer);

    private static User NewUser(int id) => new("Juan", "Perez", "juan@example.com", "Juan123", "ValidPassword#123",
        new DateTime(2000, 1, 1), Role.Player)
    { Id = id, Elo = 1537 };
}