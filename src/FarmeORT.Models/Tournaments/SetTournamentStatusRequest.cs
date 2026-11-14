using FarmeORT.Domain;
using FarmeORT.Exceptions;

namespace FarmeORT.Models.Tournaments;

// El motivo solo se usa al suspender; si falta, lo rechaza el dominio con su mensaje.
public sealed record SetTournamentStatusRequest(TournamentStatus? Status, string? Reason = null)
{
    public TournamentStatus ToStatus() =>
        Status ?? throw new ValidationException(
            "El estado del torneo es requerido: status debe ser Cancelled, Finished, Suspended o InProgress.");
}