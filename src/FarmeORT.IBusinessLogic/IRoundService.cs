using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IRoundService
{
    Round Generate(int tournamentId, int organizerId);

    IReadOnlyList<Round> GetAll(int tournamentId);
}