using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IBattleService
{
    Battle CastSkill(int battleId, int playerId, int skillId);
}
