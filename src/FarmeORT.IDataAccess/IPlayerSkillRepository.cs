using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface IPlayerSkillRepository
{
    PlayerSkill Add(PlayerSkill playerSkill);
    PlayerSkill? GetByPlayerAndSkill(int playerId, int skillId);
    IEnumerable<PlayerSkill> GetAllByPlayerId(int playerId);
    void Remove(PlayerSkill playerSkill);
}
