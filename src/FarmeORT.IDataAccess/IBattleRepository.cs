namespace FarmeORT.IDataAccess;

public interface IBattleRepository
{
    bool HasUnresolvedBattles(int userId);
}
