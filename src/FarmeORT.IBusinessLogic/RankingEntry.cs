namespace FarmeORT.IBusinessLogic;

public sealed record RankingEntry(int Position, string Nickname, int Elo, int BattlesWon, int BattlesLost);
