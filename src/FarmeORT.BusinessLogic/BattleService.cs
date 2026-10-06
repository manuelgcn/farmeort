using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class BattleService(ITournamentRepository tournaments, IPlayerSkillRepository playerSkills) : IBattleService
{
    public Battle CastSkill(int battleId, int playerId, int skillId)
    {
        var tournament = tournaments.GetByBattleId(battleId)
                         ?? throw new BattleNotFoundException($"No existe una batalla con id {battleId}.");

        throw new NotImplementedException();
    }
}
