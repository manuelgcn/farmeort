using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IPlayerSkillService
{
    PlayerSkill Add(User currentPlayer, int skillId, int level, DateOnly declarationDate);
    IEnumerable<PlayerSkill> GetAll(User currentPlayer);
    void Remove(User currentPlayer, int skillId);
}