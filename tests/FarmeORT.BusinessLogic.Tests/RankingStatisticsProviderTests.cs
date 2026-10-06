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

    [TestMethod]
    public void FinishedWinIsCounted()
    {
        var battle = NewBattle(1, 1, 2);
        battle.Resolve(1, "El rival abandono la batalla.", (winnerElo, loserElo) => (winnerElo, loserElo));
        tournaments.Setup(repository => repository.GetAll()).Returns([TournamentWith(battle)]);

        var statistics = provider.GetByPlayerId(1);

        Assert.AreEqual(new RankingStatistics(1, 0), statistics);
    }

    [TestMethod]
    public void FinishedLossIsCounted()
    {
        var battle = NewBattle(1, 1, 2);
        battle.Resolve(2, "El rival abandono la batalla.", (winnerElo, loserElo) => (winnerElo, loserElo));
        tournaments.Setup(repository => repository.GetAll()).Returns([TournamentWith(battle)]);

        var statistics = provider.GetByPlayerId(1);

        Assert.AreEqual(new RankingStatistics(0, 1), statistics);
    }

    [TestMethod]
    public void SameBattleExposedInMultipleRoundsIsCountedOnce()
    {
        var battle = NewBattle(1, 1, 2);
        battle.Resolve(1, "El rival abandono la batalla.", (winnerElo, loserElo) => (winnerElo, loserElo));
        tournaments.Setup(repository => repository.GetAll()).Returns([TournamentWith(battle, battle)]);

        var statistics = provider.GetByPlayerId(1);

        Assert.AreEqual(new RankingStatistics(1, 0), statistics);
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
