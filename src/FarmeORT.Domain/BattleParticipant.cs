using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class BattleParticipant
{
    public Registration Registration { get; }
    public bool PlaysFirst { get; }
    public int EloBefore { get; }
    public int? EloAfter { get; private set; }

    internal BattleParticipant(Registration registration, bool playsFirst)
    {
        if (registration is null)
        {
            throw new ValidationException("La inscripción del participante es requerida.");
        }

        Registration = registration;
        PlaysFirst = playsFirst;
        EloBefore = registration.Player.Elo;
    }

    internal void UpdateElo(int elo)
    {
        EloAfter = elo;
        Registration.Player.Elo = elo;
    }
}