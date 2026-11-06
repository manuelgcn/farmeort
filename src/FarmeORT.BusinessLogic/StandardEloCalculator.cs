using FarmeORT.IBusinessLogic;

namespace FarmeORT.BusinessLogic;

public sealed class StandardEloCalculator : IEloCalculator
{
    private const int MinimumElo = 100;

    public (int WinnerElo, int LoserElo) Calculate(int winnerElo, int loserElo, int kFactor) =>
        (NewRating(winnerElo, loserElo, kFactor, score: 1), NewRating(loserElo, winnerElo, kFactor, score: 0));

    private static int NewRating(int rating, int opponentRating, int kFactor, int score)
    {
        var expectedScore = 1 / (1 + Math.Pow(10, (opponentRating - rating) / 400.0));

        var newRating = (int)Math.Round(rating + (kFactor * (score - expectedScore)), MidpointRounding.AwayFromZero);

        return Math.Max(MinimumElo, newRating);
    }
}
