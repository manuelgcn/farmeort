using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IRoundService
{
    Round Generate(int tournamentId, User actor);
}