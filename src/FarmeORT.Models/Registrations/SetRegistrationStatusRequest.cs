using FarmeORT.Domain;
using FarmeORT.Exceptions;

namespace FarmeORT.Models.Registrations;

public sealed record SetRegistrationStatusRequest(RegistrationStatus? Status)
{
    public RegistrationStatus ToStatus() =>
        Status ?? throw new ValidationException("El estado de la inscripción es requerido: status debe ser Cancelled.");
}
