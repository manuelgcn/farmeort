namespace FarmeORT.Models.Battles;

public sealed record ResolveBattleRequest(int? WinnerId, string? Comment)
{
    public int ToWinnerId() => WinnerId.GetValueOrDefault();
}
