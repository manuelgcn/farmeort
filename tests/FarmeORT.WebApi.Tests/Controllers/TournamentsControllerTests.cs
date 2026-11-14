using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.EloRules;
using FarmeORT.Models.Skills;
using FarmeORT.Models.Tournaments;
using FarmeORT.WebApi.Controllers;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class TournamentsControllerTests
{
    private static User AdminActor() => new("Ada", "Admin", "ada@test.local", "Ada", "hash", new DateTime(1990, 1, 1), Role.Administrator) { Id = 7 };

    private const string SpringDescription = "Torneo abierto a todos los jugadores";

    private static readonly DateOnly StartDate = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
    private static readonly DateOnly EndDate = StartDate.AddDays(2);

    private readonly Mock<ITournamentService> service = new();
    private readonly TournamentsController controller;

    public TournamentsControllerTests()
    {
        controller = new TournamentsController(service.Object);
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
    }

    [TestMethod]
    public void GetAllPassesFiltersForAnonymousAndReturnsSummaries()
    {
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        var spring = SpringTournament();
        spring.Registrations.Add(new Registration(Organizer()));
        var expectedFilter = new TournamentFilter(TournamentStatus.Open, StartDate, EndDate, "prima", 3);
        service.Setup(s => s.GetAll(expectedFilter, null)).Returns([new TournamentSummary(spring, Organizer())]);

        var result = controller.GetAll(TournamentStatus.Open, StartDate, EndDate, "prima", 3);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        var summary = ((IEnumerable<TournamentSummaryResponse>)((OkObjectResult)result).Value!).Single();
        Assert.AreEqual(
            new TournamentSummaryResponse(1, "AURA2026", "Torneo de primavera", SpringDescription, TournamentStatus.Open,
                StartDate, EndDate, 8, 1, 7, "Ana Organizadora", new EloRuleResponse(1, "Estándar", 32)),
            summary);
    }

    [TestMethod]
    public void GetByIdReturnsDetailSeenByAuthenticatedUser()
    {
        var viewer = Organizer();
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = viewer;
        var player = new User("Juan", "Perez", "juan@farmeort.com", "Juan123", "ValidPassword#123", new DateTime(2000, 1, 1), Role.Player)
        {
            Id = 20,
            Elo = 1250,
        };
        var registration = new Registration(player);
        var spring = SpringTournament();
        spring.Registrations.Add(registration);
        service.Setup(s => s.GetDetail(1, viewer))
            .Returns(new TournamentDetail(spring, Organizer(), [new Skill { Id = 3 }], [registration]));

        var result = controller.GetById(1);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        var detail = (TournamentDetailResponse)((OkObjectResult)result).Value!;
        Assert.AreEqual("AURA2026", detail.Code);
        Assert.AreEqual(1, detail.AcceptedRegistrations);
        Assert.AreEqual("Ana Organizadora", detail.OrganizerName);
        Assert.AreEqual(3, detail.MandatorySkills.Single().Id);
        Assert.AreEqual(new TournamentPlayerResponse(20, "Juan123", 1250, RegistrationStatus.Accepted), detail.Players.Single());
        Assert.IsEmpty(detail.Rounds);
    }

    [TestMethod]
    public void PostReturnsCreatedTournamentWithItsLocation()
    {
        service.Setup(s => s.Create(It.Is<Tournament>(tournament => HasSpringAttributes(tournament)), It.Is<User>(u => u.Role == Role.Administrator)))
            .Returns(SpringTournament());

        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = AdminActor();
        var result = controller.Create(SpringRequest());

        Assert.IsInstanceOfType<CreatedAtActionResult>(result);
        var createdResult = (CreatedAtActionResult)result;
        Assert.AreEqual(nameof(TournamentsController.GetById), createdResult.ActionName);
        Assert.AreEqual(1, createdResult.RouteValues!["id"]);
        Assert.AreEqual(SpringResponse(), createdResult.Value);
    }

    [TestMethod]
    public void PutReturnsUpdatedTournament()
    {
        service.Setup(s => s.Update(1, It.Is<Tournament>(tournament => HasSpringAttributes(tournament)), It.Is<User>(u => u.Role == Role.Administrator)))
            .Returns(SpringTournament());

        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = AdminActor();
        var result = controller.Update(1, SpringRequest());

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual(SpringResponse(), ((OkObjectResult)result).Value);
    }

    [TestMethod]
    public void PatchReturnsTournamentWithItsNewStatus()
    {
        var cancelledTournament = SpringTournament();
        cancelledTournament.Cancel();
        var actor = Organizer();
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = actor;
        service.Setup(s => s.SetStatus(1, TournamentStatus.Cancelled, actor, null)).Returns(cancelledTournament);

        var result = controller.SetStatus(1, new SetTournamentStatusRequest(TournamentStatus.Cancelled));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual(SpringResponse() with { Status = TournamentStatus.Cancelled }, ((OkObjectResult)result).Value);
        service.Verify(s => s.SetStatus(1, TournamentStatus.Cancelled, actor, null), Times.Once);
    }

    [TestMethod]
    public void PatchForwardsTheSuspensionReason()
    {
        var suspendedTournament = SpringTournament();
        suspendedTournament.Status = TournamentStatus.InProgress;
        suspendedTournament.Suspend("Falla técnica en el servidor");
        var actor = Organizer();
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = actor;
        service.Setup(s => s.SetStatus(1, TournamentStatus.Suspended, actor, "Falla técnica en el servidor"))
            .Returns(suspendedTournament);

        var result = controller.SetStatus(1, new SetTournamentStatusRequest(TournamentStatus.Suspended, "Falla técnica en el servidor"));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        service.Verify(s => s.SetStatus(1, TournamentStatus.Suspended, actor, "Falla técnica en el servidor"), Times.Once);
    }

    [TestMethod]
    public void PatchWithoutStatusThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => controller.SetStatus(1, new SetTournamentStatusRequest(null)));
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void PostWithoutDatesThrowsRequiredDatesError()
    {
        var request = SpringRequest() with { StartDate = null, EndDate = null };

        var exception = Assert.ThrowsExactly<ValidationException>(() => controller.Create(request));
        Assert.AreEqual("Las fechas de inicio y de fin del torneo son requeridas.", exception.Message);
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void PostWithoutOrganizerThrows()
    {
        var request = SpringRequest() with { OrganizerId = null };

        Assert.ThrowsExactly<ValidationException>(() => controller.Create(request));
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void PutMandatorySkillsReturnsSkillsSetByAuthenticatedOrganizer()
    {
        var organizer = new User("Ana", "Organizadora", "ana@farmeort.com", "AnaOrganiza", "ClaveSegura#2026", new DateTime(1995, 5, 10), Role.Organizer);
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = organizer;
        List<Skill> mandatorySkills = [new Skill { Id = 3 }, new Skill { Id = 5 }];
        service.Setup(s => s.SetMandatorySkills(1, It.Is<List<int>>(ids => ids.SequenceEqual(new[] { 3, 5 })), organizer))
            .Returns(mandatorySkills);

        var result = controller.SetMandatorySkills(1, new SetMandatorySkillsRequest([3, 5]));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        CollectionAssert.AreEqual(
            mandatorySkills.Select(SkillResponse.FromEntity).ToList(),
            ((IEnumerable<SkillResponse>)((OkObjectResult)result).Value!).ToList());
    }

    [TestMethod]
    public void PutMandatorySkillsWithoutSkillIdsThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => controller.SetMandatorySkills(1, new SetMandatorySkillsRequest(null)));
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void GetMandatorySkillsReturnsSkillResponses()
    {
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        List<Skill> mandatorySkills = [new Skill { Id = 3 }];
        service.Setup(s => s.GetDetail(1, null))
            .Returns(new TournamentDetail(new Tournament(), Organizer(), mandatorySkills, []));

        var result = controller.GetMandatorySkills(1);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        CollectionAssert.AreEqual(
            mandatorySkills.Select(SkillResponse.FromEntity).ToList(),
            ((IEnumerable<SkillResponse>)((OkObjectResult)result).Value!).ToList());
    }

    private static User Organizer()
    {
        var organizer = new User("Ana", "Organizadora", "ana@farmeort.com", "AnaOrganiza", "ClaveSegura#2026", new DateTime(1995, 5, 10), Role.Organizer);
        organizer.Id = 7;

        return organizer;
    }

    private static bool HasSpringAttributes(Tournament tournament) =>
        tournament.Code == "AURA2026" &&
        tournament.Name == "Torneo de primavera" &&
        tournament.Description == SpringDescription &&
        tournament.StartDate == StartDate &&
        tournament.EndDate == EndDate &&
        tournament.Capacity == 8 &&
        tournament.OrganizerId == 7;

    private static TournamentRequest SpringRequest() =>
        new("AURA2026", "Torneo de primavera", SpringDescription, StartDate, EndDate, 8, 7, 1);

    private static Tournament SpringTournament()
    {
        var tournament = new Tournament
        {
            Id = 1,
            Code = "AURA2026",
            Name = "Torneo de primavera",
            Description = SpringDescription,
            Capacity = 8,
            OrganizerId = 7,
            EloRuleId = 1,
            EloRule = new EloRule { Id = 1, Name = "Estándar", KFactor = 32 },
        };
        tournament.SetDates(StartDate, EndDate);

        return tournament;
    }

    private static TournamentResponse SpringResponse() => new(
        1,
        "AURA2026",
        "Torneo de primavera",
        SpringDescription,
        StartDate,
        EndDate,
        8,
        7,
        TournamentStatus.Open,
        new EloRuleResponse(1, "Estándar", 32));
}