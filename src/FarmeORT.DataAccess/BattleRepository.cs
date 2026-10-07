using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

public sealed class BattleRepository(FarmeORTContext context) : IBattleRepository
{
    public bool HasUnresolvedBattles(int userId) => context.Set<Battle>().Any(battle =>
        (battle.Status == BattleStatus.Pending || battle.Status == BattleStatus.InArbitration) &&
        battle.Participants.Any(participant => participant.Registration.Player.Id == userId));
}
