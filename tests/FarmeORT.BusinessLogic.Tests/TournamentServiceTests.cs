using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class TournamentServiceTests
{
    private const int OrganizerId = 7;

    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly Mock<IUserRepository> users = new();
    private readonly Mock<ISkillRepository> skills = new();
    private readonly Mock<IPlayerSkillRepository> repertoire = new();
    private readonly Mock<IEloRuleRepository> eloRules = new();
    private readonly Mock<IAuditLogger> audit = new();
    private readonly TournamentService service;

    public TournamentServiceTests()
    {
        service = new TournamentService(tournaments.Object, users.Object, skills.Object, repertoire.Object, eloRules.Object, new TournamentTestTransactions(), audit.Object);
        eloRules.Setup(r => r.GetById(1)).Returns(new EloRule { Id = 1, Name = "Estándar", KFactor = 32 });
        users.Setup(r => r.GetById(OrganizerId)).Returns(UserWithRole(Role.Organizer));
        skills.Setup(r => r.GetById(It.IsAny<int>())).Returns((int id) => new Skill { Id = id });
    }

    [TestMethod]
    public void RemovingAllMandatorySkillsDescribesTheEmptySet()
    {
        var tournament = SpringTournament();
        tournament.Id = 42;
        tournament.RequiredSkillIds = [1];
        tournaments.Setup(r => r.GetById(42)).Returns(tournament);
        skills.Setup(r => r.GetById(1)).Returns(new Skill { Id = 1, Code = "OLD01" });
        var actor = Organizer();

        Assert.IsEmpty(service.SetMandatorySkills(42, [], actor));

        audit.Verify(a => a.Record(AuditEntityType.Tournament, 42,
            "Se modificaron las skills obligatorias: OLD01 → ninguna.", actor), Times.Once);
    }

    [TestMethod]
    public void OrganizerChangeDescribesDeletedPreviousOrganizerAndNewOrganizer()
    {
        var tournament = SpringTournament();
        tournament.Id = 42;
        var previous = Organizer();
        previous.MarkDeleted();
        var next = UserWithRole(Role.Organizer);
        next.Id = 8;
        next.Nickname = "NuevaOrganizadora";
        users.Setup(r => r.GetByIdIncludingDeleted(OrganizerId)).Returns(previous);
        users.Setup(r => r.GetById(8)).Returns(next);
        tournaments.Setup(r => r.GetById(42)).Returns(tournament);
        var changes = SpringTournament();
        changes.OrganizerId = 8;
        var actor = UserWithRole(Role.Administrator);

        service.Update(42, changes, actor);

        audit.Verify(a => a.Record(AuditEntityType.Tournament, 42,
            "Se modificó el torneo: Organizador: 'AnaOrganiza (#7)' → 'NuevaOrganizadora (#8)'.", actor), Times.Once);
    }

    [TestMethod]
    public void MandatorySkillsChangeRecordsOrganizerAndPreviousAndNewCodes()
    {
        var tournament = SpringTournament();
        tournament.Id = 42;
        tournament.RequiredSkillIds = [1];
        tournaments.Setup(r => r.GetById(42)).Returns(tournament);
        skills.Setup(r => r.GetById(1)).Returns(new Skill { Id = 1, Code = "OLD01" });
        skills.Setup(r => r.GetById(2)).Returns(new Skill { Id = 2, Code = "NEW02" });
        var actor = Organizer();

        var result = service.SetMandatorySkills(42, [2], actor).ToList();

        CollectionAssert.AreEqual(new[] { 2 }, result.Select(s => s.Id).ToArray());
        audit.Verify(a => a.Record(AuditEntityType.Tournament, 42,
            "Se modificaron las skills obligatorias: OLD01 → NEW02.", actor), Times.Once);
    }
    [TestMethod]
    public void UpdateWithUnknownEloRuleLeavesTournamentUnchanged()
    {
        var stored = SpringTournament();
        tournaments.Setup(r => r.GetById(1)).Returns(stored);
        var changes = SpringTournament();
        changes.Name = "Nombre que no debe guardarse";
        changes.EloRuleId = 999;

        Assert.ThrowsExactly<EloRuleNotFoundException>(() => service.Update(1, changes, UserWithRole(Role.Administrator)));

        Assert.AreEqual("Torneo de primavera", stored.Name);
        Assert.AreEqual(1, stored.EloRuleId);
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void CreateAddsTournamentToRepository()
    {
        var tournament = SpringTournament();
        tournaments.Setup(r => r.Add(tournament)).Returns(tournament);

        var createdTournament = service.Create(tournament, UserWithRole(Role.Administrator));

        Assert.AreSame(tournament, createdTournament);
        tournaments.Verify(r => r.Add(tournament), Times.Once);
    }

    [TestMethod]
    public void CreateWithDuplicateCodeThrows()
    {
        tournaments.Setup(r => r.ExistsByCode("AURA2026", null)).Returns(true);

        Assert.ThrowsExactly<TournamentCodeAlreadyExistsException>(() => service.Create(SpringTournament(), UserWithRole(Role.Administrator)));
        tournaments.Verify(r => r.Add(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void CreateWithPastStartDateThrows()
    {
        var tournament = SpringTournament();
        var yesterday = DateOnly.FromDateTime(DateTime.Today).AddDays(-1);
        tournament.SetDates(yesterday, yesterday.AddDays(2));

        Assert.ThrowsExactly<ValidationException>(() => service.Create(tournament, UserWithRole(Role.Administrator)));
        tournaments.Verify(r => r.Add(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void CreateWithUnknownOrganizerThrows()
    {
        var tournament = SpringTournament();
        tournament.OrganizerId = 99;

        Assert.ThrowsExactly<UserNotFoundException>(() => service.Create(tournament, UserWithRole(Role.Administrator)));
        tournaments.Verify(r => r.Add(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void CreateWithOrganizerWhoIsPlayerThrows()
    {
        users.Setup(r => r.GetById(OrganizerId)).Returns(UserWithRole(Role.Player));

        Assert.ThrowsExactly<OrganizerRoleRequiredException>(() => service.Create(SpringTournament(), UserWithRole(Role.Administrator)));
        tournaments.Verify(r => r.Add(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void GetByIdWithUnknownIdThrows()
    {
        Assert.ThrowsExactly<TournamentNotFoundException>(() => service.GetById(42));
    }

    [TestMethod]
    public void UpdateReplacesAttributesAndPersists()
    {
        var storedTournament = SpringTournament();
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);
        var changes = SpringTournament();
        changes.Name = "Torneo de verano";
        changes.Capacity = 16;

        var updatedTournament = service.Update(1, changes, UserWithRole(Role.Administrator));

        Assert.AreSame(storedTournament, updatedTournament);
        Assert.AreEqual("Torneo de verano", storedTournament.Name);
        Assert.AreEqual(16, storedTournament.Capacity);
        tournaments.Verify(r => r.Update(storedTournament), Times.Once);
    }

    [TestMethod]
    public void UpdateTournamentInProgressThrows()
    {
        var storedTournament = SpringTournament();
        storedTournament.Status = TournamentStatus.InProgress;
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);

        Assert.ThrowsExactly<TournamentNotOpenException>(() => service.Update(1, SpringTournament(), UserWithRole(Role.Administrator)));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void UpdateSuspendedTournamentThrows()
    {
        var storedTournament = SpringTournament();
        storedTournament.Status = TournamentStatus.InProgress;
        storedTournament.Suspend("Falla técnica");
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);

        Assert.ThrowsExactly<TournamentNotOpenException>(() => service.Update(1, SpringTournament(), UserWithRole(Role.Administrator)));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void UpdateWithCodeOfAnotherTournamentThrows()
    {
        tournaments.Setup(r => r.GetById(1)).Returns(SpringTournament());
        tournaments.Setup(r => r.ExistsByCode("AURA2026", 1)).Returns(true);

        Assert.ThrowsExactly<TournamentCodeAlreadyExistsException>(() => service.Update(1, SpringTournament(), UserWithRole(Role.Administrator)));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void UpdateWithOrganizerWhoIsPlayerThrows()
    {
        tournaments.Setup(r => r.GetById(1)).Returns(SpringTournament());
        users.Setup(r => r.GetById(OrganizerId)).Returns(UserWithRole(Role.Player));

        Assert.ThrowsExactly<OrganizerRoleRequiredException>(() => service.Update(1, SpringTournament(), UserWithRole(Role.Administrator)));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void SetStatusCancelledCancelsAndPersists()
    {
        var storedTournament = SpringTournament();
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);

        var cancelledTournament = service.SetStatus(1, TournamentStatus.Cancelled, UserWithRole(Role.Administrator));

        Assert.AreSame(storedTournament, cancelledTournament);
        Assert.AreEqual(TournamentStatus.Cancelled, storedTournament.Status);
        tournaments.Verify(r => r.Update(storedTournament), Times.Once);
    }

    [TestMethod]
    public void SetStatusToOpenThrows()
    {
        tournaments.Setup(r => r.GetById(1)).Returns(SpringTournament());

        Assert.ThrowsExactly<ValidationException>(() => service.SetStatus(1, TournamentStatus.Open, UserWithRole(Role.Administrator)));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void CancelFinishedTournamentThrows()
    {
        var storedTournament = SpringTournament();
        storedTournament.Status = TournamentStatus.Finished;
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);

        Assert.ThrowsExactly<TournamentCannotBeCancelledException>(
            () => service.SetStatus(1, TournamentStatus.Cancelled, UserWithRole(Role.Administrator)));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void CancelTournamentCancelsItsRegistrations()
    {
        var storedTournament = SpringTournament();
        storedTournament.Registrations.Add(new Registration(UserWithRole(Role.Player)));
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);

        service.SetStatus(1, TournamentStatus.Cancelled, UserWithRole(Role.Administrator));

        Assert.AreEqual(RegistrationStatus.Cancelled, storedTournament.Registrations[0].Status);
    }

    [TestMethod]
    public void UpdateCapacityBelowAcceptedRegistrationsThrows()
    {
        var storedTournament = SpringTournament();
        for (var i = 0; i < 5; i++)
        {
            storedTournament.Registrations.Add(new Registration(UserWithRole(Role.Player)));
        }

        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);
        var changes = SpringTournament();
        changes.Capacity = 4;

        Assert.ThrowsExactly<TournamentCapacityBelowRegistrationsException>(() => service.Update(1, changes, UserWithRole(Role.Administrator)));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void RejectedUpdateLeavesTournamentUnchanged()
    {
        var storedTournament = SpringTournament();
        for (var i = 0; i < 5; i++)
        {
            storedTournament.Registrations.Add(new Registration(UserWithRole(Role.Player)));
        }

        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);
        var changes = SpringTournament();
        changes.Name = "Torneo de verano";
        changes.Capacity = 4;

        Assert.ThrowsExactly<TournamentCapacityBelowRegistrationsException>(() => service.Update(1, changes, UserWithRole(Role.Administrator)));
        Assert.AreEqual("Torneo de primavera", storedTournament.Name);
    }

    [TestMethod]
    public void SetMandatorySkillsReplacesSkillsAndPersists()
    {
        var storedTournament = SpringTournament();
        storedTournament.RequiredSkillIds = [1];
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);

        var mandatorySkills = service.SetMandatorySkills(1, [3, 5], Organizer());

        CollectionAssert.AreEqual(new List<int> { 3, 5 }, storedTournament.RequiredSkillIds);
        CollectionAssert.AreEqual(new List<int> { 3, 5 }, mandatorySkills.Select(skill => skill.Id).ToList());
        tournaments.Verify(r => r.Update(storedTournament), Times.Once);
    }

    [TestMethod]
    public void SetMandatorySkillsByAnotherOrganizerThrows()
    {
        tournaments.Setup(r => r.GetById(1)).Returns(SpringTournament());
        var anotherOrganizer = Organizer();
        anotherOrganizer.Id = OrganizerId + 1;

        Assert.ThrowsExactly<NotTournamentOrganizerException>(() => service.SetMandatorySkills(1, [3], anotherOrganizer));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void SetMandatorySkillsOfTournamentInProgressThrows()
    {
        var storedTournament = SpringTournament();
        storedTournament.Status = TournamentStatus.InProgress;
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);

        Assert.ThrowsExactly<TournamentNotOpenException>(() => service.SetMandatorySkills(1, [3], Organizer()));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void SetMandatorySkillsOfSuspendedTournamentThrows()
    {
        var storedTournament = SpringTournament();
        storedTournament.Status = TournamentStatus.InProgress;
        storedTournament.Suspend("Falla técnica");
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);

        Assert.ThrowsExactly<TournamentNotOpenException>(() => service.SetMandatorySkills(1, [3], Organizer()));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void SetUnknownMandatorySkillThrows()
    {
        tournaments.Setup(r => r.GetById(1)).Returns(SpringTournament());
        skills.Setup(r => r.GetById(99)).Returns((Skill?)null);

        Assert.ThrowsExactly<SkillNotFoundException>(() => service.SetMandatorySkills(1, [3, 99], Organizer()));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void SetInactiveMandatorySkillThrows()
    {
        tournaments.Setup(r => r.GetById(1)).Returns(SpringTournament());
        var inactiveSkill = new Skill { Id = 5 };
        inactiveSkill.Deactivate();
        skills.Setup(r => r.GetById(5)).Returns(inactiveSkill);

        Assert.ThrowsExactly<InactiveSkillException>(() => service.SetMandatorySkills(1, [3, 5], Organizer()));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void KeepingAnAssociatedInactiveSkillSucceeds()
    {
        var storedTournament = SpringTournament();
        storedTournament.RequiredSkillIds = [3, 5];
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);
        var inactiveSkill = new Skill { Id = 5 };
        inactiveSkill.Deactivate();
        skills.Setup(r => r.GetById(5)).Returns(inactiveSkill);

        service.SetMandatorySkills(1, [5], Organizer());

        CollectionAssert.AreEqual(new List<int> { 5 }, storedTournament.RequiredSkillIds);
        tournaments.Verify(r => r.Update(storedTournament), Times.Once);
    }

    [TestMethod]
    public void ReaddingARemovedInactiveSkillThrows()
    {
        var storedTournament = SpringTournament();
        storedTournament.RequiredSkillIds = [3];
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);
        var inactiveSkill = new Skill { Id = 5 };
        inactiveSkill.Deactivate();
        skills.Setup(r => r.GetById(5)).Returns(inactiveSkill);

        Assert.ThrowsExactly<InactiveSkillException>(() => service.SetMandatorySkills(1, [3, 5], Organizer()));
        CollectionAssert.AreEqual(new List<int> { 3 }, storedTournament.RequiredSkillIds);
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void SetMandatorySkillsMissingInAcceptedPlayersRepertoireThrowsListingTheirNicknames()
    {
        var storedTournament = SpringTournament();
        var ana = Player(10, "ana");
        storedTournament.Registrations.Add(new Registration(Player(11, "pepe")));
        storedTournament.Registrations.Add(new Registration(ana));
        storedTournament.Registrations.Add(new Registration(Player(12, "juan")));
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);
        repertoire.Setup(r => r.GetByPlayerAndSkill(ana.Id, It.IsAny<int>()))
            .Returns((int _, int skillId) => new PlayerSkill(ana, new Skill { Id = skillId }, 3, DateOnly.FromDateTime(DateTime.Today)));

        var exception = Assert.ThrowsExactly<PlayersMissingMandatorySkillException>(
            () => service.SetMandatorySkills(1, [3, 5], Organizer()));

        StringAssert.EndsWith(exception.Message, ": pepe, juan.");
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void CancelledRegistrationsAreNotCheckedForMandatorySkills()
    {
        var storedTournament = SpringTournament();
        var cancelledRegistration = new Registration(Player(11, "pepe"));
        cancelledRegistration.Cancel();
        storedTournament.Registrations.Add(cancelledRegistration);
        tournaments.Setup(r => r.GetById(1)).Returns(storedTournament);

        service.SetMandatorySkills(1, [3], Organizer());

        CollectionAssert.AreEqual(new List<int> { 3 }, storedTournament.RequiredSkillIds);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void IdenticalMandatorySetIncludingReorderingDoesNotCreateAnEvent(bool reorder)
    {
        var tournament = SpringTournament();
        tournament.RequiredSkillIds = [1, 2];
        tournaments.Setup(r => r.GetById(42)).Returns(tournament);
        List<int> requested = reorder ? [2, 1] : [1, 2];

        var result = service.SetMandatorySkills(42, requested, Organizer());

        CollectionAssert.AreEqual(requested, result.Select(s => s.Id).ToList());
        CollectionAssert.AreEqual(requested, tournament.RequiredSkillIds);
        audit.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void AddingMandatorySkillsDescribesPreviouslyEmptySet()
    {
        var tournament = SpringTournament();
        tournament.Id = 42;
        tournaments.Setup(r => r.GetById(42)).Returns(tournament);
        skills.Setup(r => r.GetById(1)).Returns(new Skill { Id = 1, Code = "FIRST" });
        skills.Setup(r => r.GetById(2)).Returns(new Skill { Id = 2, Code = "SECOND" });
        var actor = Organizer();

        service.SetMandatorySkills(42, [1, 2], actor);

        audit.Verify(a => a.Record(AuditEntityType.Tournament, 42,
            "Se modificaron las skills obligatorias: ninguna → FIRST, SECOND.", actor), Times.Once);
    }

    private static User Player(int id, string nickname)
    {
        var player = UserWithRole(Role.Player);
        player.Id = id;
        player.Nickname = nickname;

        return player;
    }

    private static User Organizer()
    {
        var organizer = UserWithRole(Role.Organizer);
        organizer.Id = OrganizerId;

        return organizer;
    }

    private static User UserWithRole(Role role) => new(
        "Ana",
        "Organizadora",
        "ana@farmeort.com",
        "AnaOrganiza",
        "ClaveSegura#2026",
        new DateTime(1995, 5, 10),
        role);

    private static Tournament SpringTournament()
    {
        var tournament = new Tournament
        {
            Code = "AURA2026",
            Name = "Torneo de primavera",
            Description = "Torneo abierto a todos los jugadores",
            Capacity = 8,
            OrganizerId = OrganizerId,
            EloRuleId = 1,
        };
        var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
        tournament.SetDates(startDate, startDate.AddDays(2));

        return tournament;
    }
}