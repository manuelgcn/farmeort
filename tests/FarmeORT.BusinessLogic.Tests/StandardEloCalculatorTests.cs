namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class StandardEloCalculatorTests
{
    private readonly StandardEloCalculator calculator = new();

    [TestMethod]
    [DataRow(1200, 1200, 1216, 1184)]
    public void CalculateReturnsNewRatingsOfWinnerAndLoser(
        int winnerElo, int loserElo, int expectedWinnerElo, int expectedLoserElo)
    {
        var (newWinnerElo, newLoserElo) = calculator.Calculate(winnerElo, loserElo);

        Assert.AreEqual(expectedWinnerElo, newWinnerElo);
        Assert.AreEqual(expectedLoserElo, newLoserElo);
    }
}
