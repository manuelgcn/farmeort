namespace FarmeORT.IBusinessLogic;

public sealed record PlayerTurnBattle(
    int Id, int TournamentId, string TournamentName, int Round, int OpponentId, string OpponentNickname);
