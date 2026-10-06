using FarmeORT.IBusinessLogic;
using FarmeORT.WebApi.Controllers;

using Microsoft.AspNetCore.Mvc;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class RankingControllerTests
{
    private readonly Mock<IRankingService> service = new();
    private readonly RankingController controller;

    public RankingControllerTests()
    {
        controller = new RankingController(service.Object);
    }

    [TestMethod]
    public void GetRankingDefaultsToTopTenWithoutTournament()
    {
        service.Setup(ranking => ranking.GetRanking(10, null)).Returns([]);

        var result = controller.GetRanking();

        Assert.IsInstanceOfType<OkObjectResult>(result);
        service.Verify(ranking => ranking.GetRanking(10, null), Times.Once);
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void GetRankingForwardsSuppliedTopAndTournamentId()
    {
        service.Setup(ranking => ranking.GetRanking(3, 7)).Returns([]);

        var result = controller.GetRanking(top: 3, tournamentId: 7);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        service.Verify(ranking => ranking.GetRanking(3, 7), Times.Once);
        service.VerifyNoOtherCalls();
    }
}
