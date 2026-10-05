using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IRegistrationService
{
    Registration Register(int tournamentId, User player);
}
