using FarmeORT.Domain;
using FarmeORT.Exceptions;

namespace FarmeORT.Models.Tournaments;

public sealed record SetTournamentStatusRequest(TournamentStatus? Status)
{
    public TournamentStatus ToStatus() =>
        Status ?? throw new ValidationException("El estado del torneo es requerido: status debe ser Cancelled o Finished.");
}
