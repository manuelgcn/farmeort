using System.Linq.Expressions;

using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class RankingServiceTests
{
    private readonly Mock<IUserRepository> users = new();
    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly Mock<IRankingStatisticsProvider> statistics = new(MockBehavior.Strict);
    private readonly RankingService service;

    public RankingServiceTests()
    {
        service = new RankingService(users.Object, tournaments.Object, statistics.Object);
    }

    [TestMethod]
    public void GlobalRankingOrdersByCurrentEloAndAssignsSequentialPositions()
    {
        GivenUsers(Player(1, 1200), Player(2, 1600), Player(3, 1400));

        var ranking = service.GetRanking();

        CollectionAssert.AreEqual(new[]
        {
            new RankingEntry(1, "player2", 1600, 2, 3),
            new RankingEntry(2, "player3", 1400, 3, 4),
            new RankingEntry(3, "player1", 1200, 1, 2),
        }, ranking.ToList());
        tournaments.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void EqualEloUsesPlayerIdAscending()
    {
        GivenUsers(Player(3), Player(1), Player(2));

        var ranking = service.GetRanking();

        CollectionAssert.AreEqual(new[] { "player1", "player2", "player3" },
            ranking.Select(entry => entry.Nickname).ToList());
    }

    [TestMethod]
    public void TopLimitsOrderedResultsAndStatisticsCalls()
    {
        GivenUsers(Player(1, 1200), Player(3, 1600), Player(2, 1600));

        var ranking = service.GetRanking(top: 1);

        CollectionAssert.AreEqual(new[] { new RankingEntry(1, "player2", 1600, 2, 3) }, ranking.ToList());
        statistics.Verify(provider => provider.GetByPlayerId(2), Times.Once);
        statistics.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void ZeroTopThrowsBeforeAccessingRepositoriesOrStatistics()
    {
        Assert.ThrowsExactly<ValidationException>(() => service.GetRanking(top: 0, tournamentId: 99));

        users.VerifyNoOtherCalls();
        tournaments.VerifyNoOtherCalls();
        statistics.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void MissingTournamentThrowsBeforeReadingPlayersOrStatistics()
    {
        Assert.ThrowsExactly<TournamentNotFoundException>(() => service.GetRanking(tournamentId: 99));

        tournaments.Verify(repository => repository.GetById(99), Times.Once);
        users.VerifyNoOtherCalls();
        statistics.VerifyNoOtherCalls();
    }

    private void GivenUsers(params User[] players)
    {
        users.Setup(repository => repository.GetAll(It.IsAny<Expression<Func<User, bool>>>()))
            .Returns((Expression<Func<User, bool>> predicate) => players.Where(predicate.Compile()).ToList());
        foreach (var player in players)
        {
            statistics.Setup(provider => provider.GetByPlayerId(player.Id))
                .Returns(new RankingStatistics(player.Id, player.Id + 1));
        }
    }

    private static User Player(int id, int elo = 1200) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player)
        {
            Id = id,
            Elo = elo,
        };
}
