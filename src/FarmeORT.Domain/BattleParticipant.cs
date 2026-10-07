using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class BattleParticipant
{
    // Para EF Core, que no puede pasar la navegación Registration por constructor.
    private BattleParticipant()
    {
        Registration = null!;
    }

    public Registration Registration { get; private set; }
    public bool PlaysFirst { get; private set; }
    public int EloBefore { get; private set; }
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