using FarmeORT.Domain;

namespace FarmeORT.Models.Rounds;

public sealed record RoundResponse(int Id, int Number, IReadOnlyList<BattleResponse> Battles)
{
    public static RoundResponse FromEntity(Round round) => new(
        round.Id, round.Number, round.Battles.Select(BattleResponse.FromEntity).ToList());
}
