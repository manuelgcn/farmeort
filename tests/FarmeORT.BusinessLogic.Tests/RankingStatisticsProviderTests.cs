using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class RankingStatisticsProviderTests
{
    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly IRankingStatisticsProvider provider;

    public RankingStatisticsProviderTests()
    {
        provider = new RankingStatisticsProvider(tournaments.Object);
    }

    [TestMethod]
    public void NoBattlesReturnsZeroWinsAndLosses()
    {
        tournaments.Setup(repository => repository.GetAll()).Returns([]);

        var statistics = provider.GetByPlayerId(1);

        Assert.AreEqual(new RankingStatistics(0, 0), statistics);
    }
}
