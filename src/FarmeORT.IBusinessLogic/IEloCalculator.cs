namespace FarmeORT.IBusinessLogic;

public interface IEloCalculator
{
    (int WinnerElo, int LoserElo) Calculate(int winnerElo, int loserElo, int kFactor);
}
