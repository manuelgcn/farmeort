using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface ITournamentRepository
{
    Tournament Add(Tournament tournament);

    Tournament? GetById(int id);

    IEnumerable<Tournament> GetAll();

    void Update(Tournament tournament);

    bool ExistsByCode(string code, int? excludeTournamentId = null);
}
