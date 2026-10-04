using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess;

// Temporary query support until the Battle persistence story supplies its implementation.
public sealed class InMemoryBattleRepository : IBattleRepository
{
    private readonly HashSet<int> unresolvedUserIds = [];

    public bool HasUnresolvedBattles(int userId) => unresolvedUserIds.Contains(userId);

    // Fixture support only; deliberately excluded from the repository contract.
    public void MarkUserWithUnresolvedBattle(int userId) => unresolvedUserIds.Add(userId);
}
