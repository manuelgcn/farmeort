using FarmeORT.Domain;

namespace FarmeORT.Models.Battles;

// EloDelta es el ELO ganado (positivo) o perdido (negativo); null mientras la batalla no se falla.
public sealed record BattlePlayerResponse(
    int PlayerId,
    string Nickname,
    bool PlaysFirst,
    bool IsWinner,
    int EloBefore,
    int? EloAfter,
    int? EloDelta)
{
    public static BattlePlayerResponse FromEntity(BattleParticipant participant, BattleParticipant? winner) => new(
        participant.Registration.Player.Id, participant.Registration.Player.Nickname, participant.PlaysFirst,
        participant == winner, participant.EloBefore, participant.EloAfter, participant.EloAfter - participant.EloBefore);
}
