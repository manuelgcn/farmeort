using FarmeORT.Domain;

namespace FarmeORT.Models.Registrations;

public sealed record RegistrationResponse(int Id, int PlayerId, string Nickname, RegistrationStatus Status)
{
    public static RegistrationResponse FromEntity(Registration registration) => new(
        registration.Id, registration.Player.Id, registration.Player.Nickname, registration.Status);
}
