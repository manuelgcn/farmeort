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

        var statistics = Statistics(1);

        Assert.AreEqual(new RankingStatistics(0, 0), statistics);
    }

    [TestMethod]
    public void FinishedWinIsCounted()
    {
        var battle = NewBattle(1, 1, 2);
        battle.Resolve(1, "El rival abandono la batalla.", 32, (winnerElo, loserElo, _) => (winnerElo, loserElo));
        tournaments.Setup(repository => repository.GetAll()).Returns([TournamentWith(battle)]);

        var statistics = Statistics(1);

        Assert.AreEqual(new RankingStatistics(1, 0), statistics);
    }

    [TestMethod]
    public void FinishedLossIsCounted()
    {
        var battle = NewBattle(1, 1, 2);
        battle.Resolve(2, "El rival abandono la batalla.", 32, (winnerElo, loserElo, _) => (winnerElo, loserElo));
        tournaments.Setup(repository => repository.GetAll()).Returns([TournamentWith(battle)]);

        var statistics = Statistics(1);

        Assert.AreEqual(new RankingStatistics(0, 1), statistics);
    }

    [TestMethod]
    public void SameBattleExposedInMultipleRoundsIsCountedOnce()
    {
        var battle = NewBattle(1, 1, 2);
        battle.Resolve(1, "El rival abandono la batalla.", 32, (winnerElo, loserElo, _) => (winnerElo, loserElo));
        tournaments.Setup(repository => repository.GetAll()).Returns([TournamentWith(battle, battle)]);

        var statistics = Statistics(1);

        Assert.AreEqual(new RankingStatistics(1, 0), statistics);
    }

    [TestMethod]
    public void WinsAndLossesAccumulateAcrossTournamentsAndRounds()
    {
        var firstWin = FinishedBattle(1, 1, 2, 1);
        var secondWin = FinishedBattle(2, 3, 1, 1);
        var firstLoss = FinishedBattle(3, 1, 4, 4);
        var secondLoss = FinishedBattle(4, 5, 1, 5);
        tournaments.Setup(repository => repository.GetAll()).Returns(
            [TournamentWith(firstWin, firstLoss), TournamentWith(secondLoss, secondWin)]);

        var statistics = Statistics(1);

        Assert.AreEqual(new RankingStatistics(2, 2), statistics);
    }

    [TestMethod]
    public void PendingBattleIsIgnoredEvenWhenRegistrationIsEliminated()
    {
        var battle = NewBattle(1, 1, 2);
        battle.Participants[0].Registration.Eliminate();
        tournaments.Setup(repository => repository.GetAll()).Returns([TournamentWith(battle)]);

        Assert.AreEqual(new RankingStatistics(0, 0), Statistics(1));
    }

    [TestMethod]
    public void BattleInArbitrationIsIgnored()
    {
        var battle = NewBattle(1, 1, 2);
        List<Skill> repertoire = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 }, new() { Id = 4 }];
        foreach (var skill in repertoire)
        {
            battle.Cast(1, skill.Id, repertoire, []);
            battle.Cast(2, skill.Id, repertoire, []);
        }

        Assert.AreEqual(BattleStatus.InArbitration, battle.Status);
        tournaments.Setup(repository => repository.GetAll()).Returns([TournamentWith(battle)]);

        Assert.AreEqual(new RankingStatistics(0, 0), Statistics(1));
    }

    [TestMethod]
    public void CancelledBattleIsIgnored()
    {
        var battle = NewBattle(1, 1, 2);
        // Battle no expone una transición a Cancelled; se prepara el estado como en RoundServiceTests.
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, BattleStatus.Cancelled);
        tournaments.Setup(repository => repository.GetAll()).Returns([TournamentWith(battle)]);

        Assert.AreEqual(new RankingStatistics(0, 0), Statistics(1));
    }

    [TestMethod]
    public void FinishedBattleWithoutRequestedPlayerIsIgnored()
    {
        tournaments.Setup(repository => repository.GetAll()).Returns([TournamentWith(FinishedBattle(1, 2, 3, 2))]);

        Assert.AreEqual(new RankingStatistics(0, 0), Statistics(1));
    }

    [TestMethod]
    public void TournamentWithoutRoundsDoesNotCountItsChampionAsAWinner()
    {
        var tournament = new Tournament { ChampionId = 1 };
        tournament.Registrations.Add(new Registration(Player(1)));
        tournaments.Setup(repository => repository.GetAll()).Returns([tournament]);

        Assert.AreEqual(new RankingStatistics(0, 0), Statistics(1));
    }

    [TestMethod]
    public void DifferentInstancesOfTheSameBattleIdAreCountedOnceAcrossTournaments()
    {
        tournaments.Setup(repository => repository.GetAll()).Returns(
            [TournamentWith(FinishedBattle(1, 1, 2, 2)), TournamentWith(FinishedBattle(1, 1, 2, 2))]);

        Assert.AreEqual(new RankingStatistics(0, 1), Statistics(1));
    }

    [TestMethod]
    public void LaterRegistrationEliminationDoesNotEraseEarlierWins()
    {
        var win = FinishedBattle(1, 1, 2, 1);
        win.Winner!.Registration.Eliminate();
        tournaments.Setup(repository => repository.GetAll()).Returns([TournamentWith(win)]);

        Assert.AreEqual(new RankingStatistics(1, 0), Statistics(1));
    }

    [TestMethod]
    public void SeveralPlayersAreCountedFromASingleRepositoryRead()
    {
        tournaments.Setup(repository => repository.GetAll()).Returns(
            [TournamentWith(FinishedBattle(1, 1, 2, 1), FinishedBattle(2, 3, 1, 3))]);

        var statistics = provider.GetByPlayerIds([1, 2, 3, 4]);

        Assert.AreEqual(new RankingStatistics(1, 1), statistics[1]);
        Assert.AreEqual(new RankingStatistics(0, 1), statistics[2]);
        Assert.AreEqual(new RankingStatistics(1, 0), statistics[3]);
        Assert.AreEqual(new RankingStatistics(0, 0), statistics[4]);
        tournaments.Verify(repository => repository.GetAll(), Times.Once);
    }

    private RankingStatistics Statistics(int playerId) => provider.GetByPlayerIds([playerId])[playerId];

    private static Battle FinishedBattle(int id, int firstPlayerId, int secondPlayerId, int winnerId)
    {
        var battle = NewBattle(id, firstPlayerId, secondPlayerId);
        battle.Resolve(winnerId, "El rival abandono la batalla.", 32, (winnerElo, loserElo, _) => (winnerElo, loserElo));
        return battle;
    }

    private static Tournament TournamentWith(params Battle[] battles)
    {
        var tournament = new Tournament();
        foreach (var battle in battles)
        {
            foreach (var participant in battle.Participants)
            {
                if (!tournament.Registrations.Contains(participant.Registration))
                {
                    tournament.Registrations.Add(participant.Registration);
                }
            }

            tournament.AddRound([battle]);
        }

        return tournament;
    }

    private static Battle NewBattle(int id, int firstPlayerId, int secondPlayerId) =>
        new(new Registration(Player(firstPlayerId)), new Registration(Player(secondPlayerId)), firstPlaysFirst: true)
        { Id = id };

    private static User Player(int id) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "PepePassword#12345",
            new DateTime(2000, 1, 1), Role.Player)
        { Id = id };
}