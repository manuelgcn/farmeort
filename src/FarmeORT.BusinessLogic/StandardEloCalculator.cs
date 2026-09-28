using FarmeORT.IBusinessLogic;

namespace FarmeORT.BusinessLogic;

public sealed class StandardEloCalculator : IEloCalculator
{
    private const int KFactor = 32;
    private const int MinimumElo = 100;

    public (int WinnerElo, int LoserElo) Calculate(int winnerElo, int loserElo) =>
        (NewRating(winnerElo, loserElo, score: 1), NewRating(loserElo, winnerElo, score: 0));

    private static int NewRating(int rating, int opponentRating, int score)
    {
        var expectedScore = 1 / (1 + Math.Pow(10, (opponentRating - rating) / 400.0));

        var newRating = (int)Math.Round(rating + (KFactor * (score - expectedScore)), MidpointRounding.AwayFromZero);

        return Math.Max(MinimumElo, newRating);
    }
}
