using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class TournamentQueryTests
{
    private const int OrganizerId = 7;

    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly Mock<IUserRepository> users = new();
    private readonly Mock<ISkillRepository> skills = new();
    private readonly TournamentService service;
    private readonly User organizer = UserWithRole(OrganizerId, "AnaOrganiza", Role.Organizer);

    public TournamentQueryTests()
    {
        service = new TournamentService(tournaments.Object, users.Object, skills.Object, Mock.Of<IPlayerSkillRepository>(), Mock.Of<IEloRuleRepository>(), new TournamentTestTransactions(), Mock.Of<IAuditLogger>());
        users.Setup(r => r.GetById(OrganizerId)).Returns(organizer);
        users.Setup(r => r.GetByIdIncludingDeleted(OrganizerId)).Returns(organizer);
    }

    [TestMethod]
    public void GetAllReturnsTournamentsWithTheirOrganizer()
    {
        var spring = SpringTournament();
        StubTournaments(spring);

        var summary = service.GetAll(new TournamentFilter(), viewer: null).Single();

        Assert.AreSame(spring, summary.Tournament);
        Assert.AreSame(organizer, summary.Organizer);
    }

    [TestMethod]
    public void GetAllShowsTournamentsWhoseOrganizerWasDeleted()
    {
        organizer.MarkDeleted();
        users.Setup(r => r.GetById(OrganizerId)).Returns((User?)null);
        users.Setup(r => r.GetByIdIncludingDeleted(OrganizerId)).Returns(organizer);
        StubTournaments(CancelledTournament());

        var summary = service.GetAll(new TournamentFilter(), organizer).Single();

        Assert.AreSame(organizer, summary.Organizer);
    }

    [TestMethod]
    public void GetAllForAnonymousExcludesCancelledTournaments()
    {
        var spring = SpringTournament();
        var cancelled = CancelledTournament();
        StubTournaments(spring, cancelled);

        var summaries = service.GetAll(new TournamentFilter(), viewer: null);

        Assert.AreSame(spring, summaries.Single().Tournament);
    }

    [TestMethod]
    public void GetAllForAuthenticatedPlayerIncludesCancelledTournaments()
    {
        StubTournaments(SpringTournament(), CancelledTournament());

        var summaries = service.GetAll(new TournamentFilter(), UserWithRole(20, "Juan123", Role.Player));

        Assert.HasCount(2, summaries.ToList());
    }

    [TestMethod]
    public void GetAllFiltersByStatus()
    {
        var cancelled = CancelledTournament();
        StubTournaments(SpringTournament(), cancelled);

        var summaries = service.GetAll(new TournamentFilter(Status: TournamentStatus.Cancelled), organizer);

        Assert.AreSame(cancelled, summaries.Single().Tournament);
    }

    [TestMethod]
    public void GetAllFiltersByNameContainingIgnoringCase()
    {
        var winter = SpringTournament("INVIERNO26", "Copa de invierno");
        StubTournaments(SpringTournament(), winter);

        var summaries = service.GetAll(new TournamentFilter(Name: "INVIER"), viewer: null);

        Assert.AreSame(winter, summaries.Single().Tournament);
    }

    [TestMethod]
    public void GetAllFiltersByMandatorySkill()
    {
        var withSkill = SpringTournament("MEWING2026", "Copa de mewing");
        withSkill.RequiredSkillIds = [3, 5];
        StubTournaments(SpringTournament(), withSkill);

        var summaries = service.GetAll(new TournamentFilter(MandatorySkillId: 5), viewer: null);

        Assert.AreSame(withSkill, summaries.Single().Tournament);
    }

    [TestMethod]
    public void GetAllFromDateReturnsTournamentsEndingOnOrAfterIt()
    {
        var spring = SpringTournament();
        var summer = SpringTournament("VERANO2026", "Copa de verano", startInDays: 20);
        StubTournaments(spring, summer);

        var summaries = service.GetAll(new TournamentFilter(From: spring.EndDate.AddDays(1)), viewer: null);

        Assert.AreSame(summer, summaries.Single().Tournament);
    }

    [TestMethod]
    public void GetAllToDateReturnsTournamentsStartingOnOrBeforeIt()
    {
        var spring = SpringTournament();
        var summer = SpringTournament("VERANO2026", "Copa de verano", startInDays: 20);
        StubTournaments(spring, summer);

        var summaries = service.GetAll(new TournamentFilter(To: spring.StartDate), viewer: null);

        Assert.AreSame(spring, summaries.Single().Tournament);
    }

    [TestMethod]
    public void GetAllCombinesFilters()
    {
        var springWithSkill = SpringTournament();
        springWithSkill.RequiredSkillIds = [5];
        var summerWithSkill = SpringTournament("VERANO2026", "Torneo de verano", startInDays: 20);
        summerWithSkill.RequiredSkillIds = [5];
        var springWithoutSkill = SpringTournament("OTRO2026", "Torneo de primavera B");
        StubTournaments(springWithSkill, summerWithSkill, springWithoutSkill);

        var summaries = service.GetAll(
            new TournamentFilter(TournamentStatus.Open, To: springWithSkill.EndDate, Name: "torneo", MandatorySkillId: 5),
            viewer: null);

        Assert.AreSame(springWithSkill, summaries.Single().Tournament);
    }

    [TestMethod]
    public void GetAllWithFromAfterToThrows()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        Assert.ThrowsExactly<ValidationException>(() =>
            service.GetAll(new TournamentFilter(From: today, To: today.AddDays(-1)), viewer: null));
    }

    [TestMethod]
    public void GetDetailReturnsTournamentWithOrganizerAndMandatorySkills()
    {
        var spring = SpringTournament();
        spring.RequiredSkillIds = [3, 5];
        tournaments.Setup(r => r.GetById(1)).Returns(spring);
        skills.Setup(r => r.GetById(It.IsAny<int>())).Returns((int id) => new Skill { Id = id });

        var detail = service.GetDetail(1, viewer: null);

        Assert.AreSame(spring, detail.Tournament);
        Assert.AreSame(organizer, detail.Organizer);
        CollectionAssert.AreEqual(new[] { 3, 5 }, detail.MandatorySkills.Select(skill => skill.Id).ToArray());
    }

    [TestMethod]
    public void GetDetailShowsTournamentWhoseOrganizerWasDeleted()
    {
        organizer.MarkDeleted();
        users.Setup(r => r.GetById(OrganizerId)).Returns((User?)null);
        tournaments.Setup(r => r.GetById(1)).Returns(SpringTournament());

        var detail = service.GetDetail(1, viewer: null);

        Assert.AreSame(organizer, detail.Organizer);
    }

    [TestMethod]
    public void GetDetailListsAcceptedAndEliminatedPlayersButNotCancelledOnes()
    {
        var spring = SpringTournament();
        var accepted = new Registration(UserWithRole(20, "Aceptado", Role.Player));
        var eliminated = new Registration(UserWithRole(21, "Eliminado", Role.Player));
        eliminated.Eliminate();
        var cancelled = new Registration(UserWithRole(22, "Cancelado", Role.Player));
        cancelled.Cancel();
        spring.Registrations.AddRange([accepted, eliminated, cancelled]);
        tournaments.Setup(r => r.GetById(1)).Returns(spring);

        var detail = service.GetDetail(1, viewer: null);

        CollectionAssert.AreEqual(new[] { accepted, eliminated }, detail.Players.ToArray());
    }

    [TestMethod]
    public void GetDetailOfCancelledTournamentForAnonymousThrowsNotFound()
    {
        tournaments.Setup(r => r.GetById(1)).Returns(CancelledTournament());

        Assert.ThrowsExactly<TournamentNotFoundException>(() => service.GetDetail(1, viewer: null));
    }

    [TestMethod]
    public void GetDetailOfCancelledTournamentForAuthenticatedPlayerReturnsIt()
    {
        var cancelled = CancelledTournament();
        tournaments.Setup(r => r.GetById(1)).Returns(cancelled);

        var detail = service.GetDetail(1, UserWithRole(20, "Juan123", Role.Player));

        Assert.AreSame(cancelled, detail.Tournament);
    }

    [TestMethod]
    public void GetDetailOfUnknownTournamentThrowsNotFound()
    {
        Assert.ThrowsExactly<TournamentNotFoundException>(() => service.GetDetail(42, organizer));
    }

    private static Tournament CancelledTournament()
    {
        var tournament = SpringTournament("CANCEL2026", "Torneo cancelado");
        tournament.Cancel();

        return tournament;
    }

    private void StubTournaments(params Tournament[] stored) =>
        tournaments.Setup(r => r.GetAll(It.IsAny<Expression<Func<Tournament, bool>>>()))
            .Returns((Expression<Func<Tournament, bool>> predicate) => stored.Where(predicate.Compile()));

    private static User UserWithRole(int id, string nickname, Role role)
    {
        var user = new User(
            "Ana",
            "Organizadora",
            $"{nickname}@farmeort.com",
            nickname,
            "ClaveSegura#2026",
            new DateTime(1995, 5, 10),
            role);
        user.Id = id;

        return user;
    }

    private static Tournament SpringTournament(
        string code = "AURA2026",
        string name = "Torneo de primavera",
        int startInDays = 7)
    {
        var tournament = new Tournament
        {
            Code = code,
            Name = name,
            Description = "Torneo abierto a todos los jugadores",
            Capacity = 8,
            OrganizerId = OrganizerId,
        };
        var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(startInDays);
        tournament.SetDates(startDate, startDate.AddDays(2));

        return tournament;
    }
}