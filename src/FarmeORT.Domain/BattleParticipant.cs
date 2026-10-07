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

    // El ELO pudo cambiar desde la creación si el jugador falló batallas en otro torneo:
    // el previo se vuelve a tomar al fallar para que EloAfter - EloBefore sea lo ganado o perdido acá.
    internal void UpdateElo(int elo)
    {
        EloBefore = Registration.Player.Elo;
        EloAfter = elo;
        Registration.Player.Elo = elo;
    }
}