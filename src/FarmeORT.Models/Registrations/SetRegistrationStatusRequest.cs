using FarmeORT.Domain;

namespace FarmeORT.Models.Registrations;

public sealed record SetRegistrationStatusRequest(RegistrationStatus? Status)
{
    public RegistrationStatus ToStatus() => Status!.Value;
}
