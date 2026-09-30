using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

public sealed class InMemoryPlayerSkillRepository : IPlayerSkillRepository
{
    private readonly List<PlayerSkill> declarations = [];

    public PlayerSkill Add(PlayerSkill playerSkill)
    {
        declarations.Add(playerSkill);
        return playerSkill;
    }

    public PlayerSkill? GetByPlayerAndSkill(int playerId, int skillId) =>
        declarations.FirstOrDefault(declaration => declaration.Player.Id == playerId && declaration.Skill.Id == skillId);

    public IEnumerable<PlayerSkill> GetAllByPlayerId(int playerId) =>
        declarations.Where(declaration => declaration.Player.Id == playerId).ToList();

    public void Remove(PlayerSkill playerSkill) => declarations.Remove(playerSkill);
}
