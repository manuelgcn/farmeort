using FarmeORT.IBusinessLogic;

namespace FarmeORT.Models.Battles;

public sealed record BattleOpponentResponse(int PlayerId, string Nickname);

public sealed record PlayerTurnBattleResponse(
    int Id, int TournamentId, string TournamentName, int Round, BattleOpponentResponse Opponent)
{
    public static PlayerTurnBattleResponse FromEntity(PlayerTurnBattle battle) => new(
        battle.Id, battle.TournamentId, battle.TournamentName, battle.Round,
        new BattleOpponentResponse(battle.OpponentId, battle.OpponentNickname));
}
