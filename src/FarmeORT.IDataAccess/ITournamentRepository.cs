using System.Linq.Expressions;

using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface ITournamentRepository
{
    Tournament Add(Tournament tournament);

    Tournament? GetById(int id);

    Tournament? GetByBattleId(int battleId);

    IEnumerable<Tournament> GetAll();

    IEnumerable<Tournament> GetAll(Expression<Func<Tournament, bool>> predicate);

    IReadOnlyList<TurnBattleData> GetTurnBattles(int playerId);

    void Update(Tournament tournament);

    bool ExistsByCode(string code, int? excludeTournamentId = null);
}
