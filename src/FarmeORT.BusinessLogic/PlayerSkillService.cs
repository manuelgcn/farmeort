using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class PlayerSkillService(ISkillRepository skills, IPlayerSkillRepository repertoire) : IPlayerSkillService
{
    public PlayerSkill Add(User currentPlayer, int skillId, int level, DateTime declarationDate)
    {
        var skill = skills.GetById(skillId) ?? throw new SkillNotFoundException($"No existe una skill con id {skillId}.");
        var declaration = new PlayerSkill(currentPlayer, skill, level, declarationDate);

        if (repertoire.GetByPlayerAndSkill(currentPlayer.Id, skillId) is not null)
        {
            throw new PlayerSkillAlreadyDeclaredException("La skill ya está declarada en el repertorio del jugador.");
        }

        return repertoire.Add(declaration);
    }

    public IEnumerable<PlayerSkill> GetAll(User currentPlayer) => repertoire.GetAllByPlayerId(currentPlayer.Id);
}
