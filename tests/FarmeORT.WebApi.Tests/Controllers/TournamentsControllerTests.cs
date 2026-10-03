using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Tournaments;
using FarmeORT.WebApi.Controllers;

using Microsoft.AspNetCore.Mvc;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class TournamentsControllerTests
{
    private const string SpringDescription = "Torneo abierto a todos los jugadores";

    private static readonly DateOnly StartDate = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
    private static readonly DateOnly EndDate = StartDate.AddDays(2);

    private readonly Mock<ITournamentService> service = new();
    private readonly TournamentsController controller;

    public TournamentsControllerTests()
    {
        controller = new TournamentsController(service.Object);
    }

    [TestMethod]
    public void GetByIdReturnsTournamentResponse()
    {
        service.Setup(s => s.GetById(1)).Returns(SpringTournament());

        var result = controller.GetById(1);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual(SpringResponse(), ((OkObjectResult)result).Value);
    }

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
        TournamentStatus.Open);
}