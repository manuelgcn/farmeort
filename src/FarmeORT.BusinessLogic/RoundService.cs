using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class RoundService(
    ITournamentRepository tournaments,
    IPairingStrategy pairing,
    IBattleFactory factory) : IRoundService
{
    public Round Generate(int tournamentId, int organizerId)
    {
        var tournament = tournaments.GetById(tournamentId)
            ?? throw new TournamentNotFoundException($"No existe un torneo con id {tournamentId}.");

        EnsureOrganizer(tournament, organizerId);
        tournament.EnsureIsOpen();

        return null!;
    }

    private static void EnsureOrganizer(Tournament tournament, int organizerId)
    {
        if (tournament.OrganizerId != organizerId)
        {
            throw new NotTournamentOrganizerException("Solo el organizador del torneo puede generar una ronda.");
        }
    }
}
