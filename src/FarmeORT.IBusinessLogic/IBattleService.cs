using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IBattleService
{
    Battle CastSkill(int battleId, int playerId, int skillId);

    Battle Resolve(int battleId, int organizerId, int winnerId, string? comment);

    IEnumerable<BattleDetail> GetAll(BattleFilter filter, User viewer);

    BattleDetail GetDetail(int battleId, User viewer);

    IEnumerable<PlayerTurnBattle> GetMyTurnBattles(int playerId);
}
