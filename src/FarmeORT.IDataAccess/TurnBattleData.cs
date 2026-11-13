namespace FarmeORT.IDataAccess;

public sealed record TurnBattleData(
    int Id, int TournamentId, string TournamentName, int Round, int OpponentId, string OpponentNickname);
