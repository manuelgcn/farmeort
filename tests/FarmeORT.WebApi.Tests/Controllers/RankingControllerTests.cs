using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Ranking;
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

    [TestMethod]
    public void GetRankingMapsEveryEntryToSuccessfulResponse()
    {
        service.Setup(ranking => ranking.GetRanking(2, 7)).Returns(
        [
            new RankingEntry(1, "Champion", 1800, 12, 3),
            new RankingEntry(2, "Challenger", 1500, 7, 9),
        ]);

        var result = controller.GetRanking(top: 2, tournamentId: 7);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        var ok = (OkObjectResult)result;
        Assert.AreEqual(200, ok.StatusCode);
        Assert.IsInstanceOfType<IEnumerable<RankingResponse>>(ok.Value);
        CollectionAssert.AreEqual(new[]
        {
            new RankingResponse(1, "Champion", 1800, 12, 3),
            new RankingResponse(2, "Challenger", 1500, 7, 9),
        }, ((IEnumerable<RankingResponse>)ok.Value).ToList());
    }
}
