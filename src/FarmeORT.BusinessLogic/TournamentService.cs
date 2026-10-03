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
        EnsureOrganizerIsValid(tournament.OrganizerId);

        return tournaments.Add(tournament);
    }

    private void EnsureOrganizerIsValid(int organizerId)
    {
        _ = users.GetById(organizerId) ?? throw new UserNotFoundException($"No existe un usuario con id {organizerId}.");
    }

    private void EnsureCodeIsAvailable(string code, int? excludeTournamentId = null)
    {
        if (tournaments.ExistsByCode(code, excludeTournamentId))
        {
            throw new TournamentCodeAlreadyExistsException($"Ya existe un torneo con el código '{code}'.");
        }
    }
}