using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess;

public sealed class PlayerSkillRepository(FarmeORTContext context) : IPlayerSkillRepository
{
    public PlayerSkill Add(PlayerSkill playerSkill)
    {
        context.Users.Attach(playerSkill.Player);
        context.Skills.Attach(playerSkill.Skill);
        context.PlayerSkills.Add(playerSkill);
        context.SaveChanges();
        return playerSkill;
    }

    public PlayerSkill? GetByPlayerAndSkill(int playerId, int skillId) =>
        WithNavigations().FirstOrDefault(declaration => declaration.Player.Id == playerId && declaration.Skill.Id == skillId);

    public IEnumerable<PlayerSkill> GetAllByPlayerId(int playerId) =>
        WithNavigations().Where(declaration => declaration.Player.Id == playerId).ToList();

    public void Remove(PlayerSkill playerSkill)
    {
        context.PlayerSkills.Remove(playerSkill);
        context.SaveChanges();
    }

    private IQueryable<PlayerSkill> WithNavigations() =>
        context.PlayerSkills.Include(declaration => declaration.Player).Include(declaration => declaration.Skill);
}
