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
        var organizer = users.GetById(organizerId)
            ?? throw new UserNotFoundException($"No existe un usuario con id {organizerId}.");

        if (organizer.Role != Role.Organizer)
        {
            throw new OrganizerRoleRequiredException(
                $"El usuario {organizerId} no tiene rol Organizador y no puede organizar torneos.");
        }
    }

    public Tournament GetById(int id) =>
        tournaments.GetById(id) ?? throw new TournamentNotFoundException($"No existe un torneo con id {id}.");

    private void EnsureCodeIsAvailable(string code, int? excludeTournamentId = null)
    {
        if (tournaments.ExistsByCode(code, excludeTournamentId))
        {
            throw new TournamentCodeAlreadyExistsException($"Ya existe un torneo con el código '{code}'.");
        }
    }
}