using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

// La API usa BattleRepository (EF Core); este reemplaza a ese en los tests de integración (InMemoryApiFactory).
public sealed class InMemoryBattleRepository : IBattleRepository
{
    private readonly HashSet<int> unresolvedUserIds = [];

    public bool HasUnresolvedBattles(int userId) => unresolvedUserIds.Contains(userId);

    // Fixture support only; deliberately excluded from the repository contract.
    public void MarkUserWithUnresolvedBattle(int userId) => unresolvedUserIds.Add(userId);
}