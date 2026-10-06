using System.Linq.Expressions;

using FarmeORT.DataAccess;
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

    [TestMethod]
    public void TournamentRankingIncludesOnlyRegisteredPlayersBeforeApplyingTop()
    {
        var registered = Player(2, 1400);
        GivenUsers(Player(1, 1800), registered, Player(3, 1200));
        GivenTournament(new Registration(registered));

        var ranking = service.GetRanking(top: 1, tournamentId: 7);

        CollectionAssert.AreEqual(new[] { new RankingEntry(1, "player2", 1400, 2, 3) }, ranking.ToList());
        statistics.Verify(provider => provider.GetByPlayerId(2), Times.Once);
        statistics.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void GlobalRankingExcludesUsersWhoseCurrentRoleIsNotPlayer()
    {
        var administrator = Player(1, 2000);
        administrator.Role = Role.Administrator;
        var organizer = Player(2, 1800);
        organizer.Role = Role.Organizer;
        GivenUsers(administrator, organizer, Player(3, 1400));

        var ranking = service.GetRanking(top: 1);

        Assert.AreEqual("player3", ranking.Single().Nickname);
        statistics.Verify(provider => provider.GetByPlayerId(3), Times.Once);
        statistics.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void DefaultTopReturnsTenPlayersAndOnlyReadsTheirStatistics()
    {
        GivenUsers(Enumerable.Range(1, 12).Select(id => Player(id, 1200 + id)).ToArray());

        IRankingService rankingService = service;
        var ranking = rankingService.GetRanking();

        CollectionAssert.AreEqual(Enumerable.Range(3, 10).Reverse().Select(id => $"player{id}").ToList(),
            ranking.Select(entry => entry.Nickname).ToList());
        CollectionAssert.AreEqual(Enumerable.Range(1, 10).ToList(), ranking.Select(entry => entry.Position).ToList());
        foreach (var id in Enumerable.Range(3, 10))
        {
            statistics.Verify(provider => provider.GetByPlayerId(id), Times.Once);
        }

        statistics.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(int.MinValue)]
    public void NegativeTopThrowsBeforeAccessingData(int top)
    {
        Assert.ThrowsExactly<ValidationException>(() => service.GetRanking(top));

        users.VerifyNoOtherCalls();
        tournaments.VerifyNoOtherCalls();
        statistics.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void RepeatedRegistrationsWithTheSamePlayerIdProduceOneEntry()
    {
        GivenUsers(Player(1, 1400), Player(2, 1200));
        GivenTournament(new Registration(Player(1)), new Registration(Player(1)), new Registration(Player(2)));

        var ranking = service.GetRanking(top: 2, tournamentId: 7);

        CollectionAssert.AreEqual(new[] { "player1", "player2" }, ranking.Select(entry => entry.Nickname).ToList());
        CollectionAssert.AreEqual(new[] { 1, 2 }, ranking.Select(entry => entry.Position).ToList());
        statistics.Verify(provider => provider.GetByPlayerId(1), Times.Once);
        statistics.Verify(provider => provider.GetByPlayerId(2), Times.Once);
        statistics.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(RegistrationStatus.Accepted)]
    [DataRow(RegistrationStatus.Cancelled)]
    [DataRow(RegistrationStatus.Eliminated)]
    public void RegistrationStatusDoesNotRemoveHistoricalMembership(RegistrationStatus status)
    {
        var player = Player(1);
        var registration = new Registration(player);
        if (status == RegistrationStatus.Cancelled)
        {
            registration.Cancel();
        }
        else if (status == RegistrationStatus.Eliminated)
        {
            registration.Eliminate();
        }

        GivenUsers(player);
        GivenTournament(registration);

        var ranking = service.GetRanking(tournamentId: 7);

        Assert.AreEqual(new RankingEntry(1, "player1", 1200, 1, 2), ranking.Single());
    }

    [TestMethod]
    public void TournamentRankingUsesCurrentUserRoleNicknameAndElo()
    {
        GivenTournament(new Registration(Player(1)), new Registration(Player(2)), new Registration(Player(3)));
        var administrator = Player(1, 2000);
        administrator.Role = Role.Administrator;
        var organizer = Player(2, 1800);
        organizer.Role = Role.Organizer;
        var player = Player(3, 1600);
        player.Nickname = "updatedNickname";
        GivenUsers(administrator, organizer, player);

        var ranking = service.GetRanking(tournamentId: 7);

        Assert.AreEqual(new RankingEntry(1, "updatedNickname", 1600, 3, 4), ranking.Single());
        statistics.Verify(provider => provider.GetByPlayerId(3), Times.Once);
        statistics.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void RankingPreservesRepositoryExclusionOfSoftDeletedUsers(bool filterByTournament)
    {
        var repository = new InMemoryUserRepository();
        var deleted = Player(1, 2000);
        var active = Player(2, 1400);
        repository.Add(deleted);
        repository.Add(active);
        repository.Remove(deleted);
        GivenTournament(new Registration(deleted), new Registration(active));
        statistics.Setup(provider => provider.GetByPlayerId(active.Id)).Returns(new RankingStatistics(8, 3));
        var rankingService = new RankingService(repository, tournaments.Object, statistics.Object);

        var ranking = rankingService.GetRanking(tournamentId: filterByTournament ? 7 : null);

        Assert.AreEqual(new RankingEntry(1, "player2", 1400, 8, 3), ranking.Single());
        statistics.Verify(provider => provider.GetByPlayerId(active.Id), Times.Once);
        statistics.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void EmptyTournamentReturnsNoPlayersOrStatistics()
    {
        GivenUsers(Player(1));
        GivenTournament();

        var ranking = service.GetRanking(tournamentId: 7);

        Assert.IsEmpty(ranking);
        statistics.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void EmptyGlobalRankingReturnsNoPlayersOrStatistics()
    {
        GivenUsers();

        var ranking = service.GetRanking();

        Assert.IsEmpty(ranking);
        statistics.VerifyNoOtherCalls();
    }

    private void GivenTournament(params Registration[] registrations)
    {
        var tournament = new Tournament { Id = 7 };
        tournament.Registrations.AddRange(registrations);
        tournaments.Setup(repository => repository.GetById(7)).Returns(tournament);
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
