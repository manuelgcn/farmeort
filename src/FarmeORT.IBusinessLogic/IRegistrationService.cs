using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IRegistrationService
{
    Registration Register(int tournamentId, User player);

    Registration SetStatus(int tournamentId, int registrationId, RegistrationStatus status, User player);
}
