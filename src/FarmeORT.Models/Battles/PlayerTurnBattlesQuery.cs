using FarmeORT.Exceptions;

namespace FarmeORT.Models.Battles;

public sealed record PlayerTurnBattlesQuery(IReadOnlyList<string?> MyTurn, bool HasPlayerId)
{
    public void Validate()
    {
        if (HasPlayerId)
        {
            throw new ValidationException("Esta consulta obtiene el jugador de la sesión y no admite playerId.");
        }

        if (MyTurn.Count != 0 && (MyTurn.Count != 1 || !bool.TryParse(MyTurn[0], out var myTurn)))
        {
            throw new ValidationException("myTurn debe contener un único booleano válido.");
        }

        if (MyTurn.Count == 1 && !bool.Parse(MyTurn[0]!))
        {
            throw new ValidationException("Esta consulta solo admite myTurn=true.");
        }
    }
}
