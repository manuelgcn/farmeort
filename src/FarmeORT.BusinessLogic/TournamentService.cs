using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class TournamentService(ITournamentRepository tournaments, IUserRepository users) : ITournamentService
{
    public Tournament Create(Tournament tournament)
    {
        EnsureCodeIsAvailable(tournament.Code);

        return tournaments.Add(tournament);
    }

    private void EnsureCodeIsAvailable(string code, int? excludeTournamentId = null)
    {
        if (tournaments.ExistsByCode(code, excludeTournamentId))
        {
            throw new TournamentCodeAlreadyExistsException($"Ya existe un torneo con el código '{code}'.");
        }
    }
}