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

        var battle = tournament.GetRounds().SelectMany(round => round.Battles).Single(battle => battle.Id == battleId);
        battle.Cast(playerId, skillId, playerSkills.GetAllByPlayerId(playerId).Select(playerSkill => playerSkill.Skill),
            tournament.RequiredSkillIds);
        tournaments.Update(tournament);

        return battle;
    }
}
