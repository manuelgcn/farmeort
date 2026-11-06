namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class StandardEloCalculatorTests
{
    private readonly StandardEloCalculator calculator = new();

    [TestMethod]
    public void ZeroKFactorKeepsBothRatingsUnchanged()
    {
        var (newWinnerElo, newLoserElo) = calculator.Calculate(1200, 1600, 0);

        Assert.AreEqual(1200, newWinnerElo);
        Assert.AreEqual(1600, newLoserElo);
    }

    [TestMethod]
    [DataRow(1200, 1200, 1216, 1184)]
    [DataRow(1600, 1200, 1603, 1197)]
    [DataRow(1200, 1600, 1229, 1571)]
    public void CalculateReturnsNewRatingsOfWinnerAndLoser(
        int winnerElo, int loserElo, int expectedWinnerElo, int expectedLoserElo)
    {
        var (newWinnerElo, newLoserElo) = calculator.Calculate(winnerElo, loserElo);

        Assert.AreEqual(expectedWinnerElo, newWinnerElo);
        Assert.AreEqual(expectedLoserElo, newLoserElo);
    }

    [TestMethod]
    public void CalculateDoesNotDropLoserBelowFloor()
    {
        var (_, newLoserElo) = calculator.Calculate(110, 110);

        Assert.AreEqual(100, newLoserElo);
    }

    // Si el perdedor se calculara contra el ELO ya actualizado del ganador (1024) daria 1177.
    [TestMethod]
    public void CalculateUsesPreviousRatingsOfBothPlayers()
    {
        var (newWinnerElo, newLoserElo) = calculator.Calculate(1000, 1200);

        Assert.AreEqual(1024, newWinnerElo);
        Assert.AreEqual(1176, newLoserElo);
    }
}
