using FarmeORT.Domain;

namespace FarmeORT.Models.Rounds;

// WinnerId es null hasta el fallo: el detalle del torneo (1.3) dibuja el cuadro con ganadores.
public sealed record BattleResponse(
    int Id,
    BattleStatus Status,
    IReadOnlyList<BattleParticipantResponse> Participants,
    int? WinnerId)
{
    public static BattleResponse FromEntity(Battle battle) => new(
        battle.Id, battle.Status, battle.Participants.Select(BattleParticipantResponse.FromEntity).ToList(),
        battle.Winner?.Registration.Player.Id);
}
