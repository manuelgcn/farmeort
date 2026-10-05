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

        return null!;
    }
}
