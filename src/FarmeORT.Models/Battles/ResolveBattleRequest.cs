using FarmeORT.Exceptions;

namespace FarmeORT.Models.Battles;

public sealed record ResolveBattleRequest(int? WinnerId, string? Comment)
{
    public int ToWinnerId() =>
        WinnerId ?? throw new ValidationException("El ganador de la batalla es requerido: winnerId.");
}
