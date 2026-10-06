namespace FarmeORT.Domain;

public sealed class BattleTurn(int number, User player, Skill skill)
{
    public int Number { get; } = number;
    public User Player { get; } = player;
    public Skill Skill { get; } = skill;
    public DateTime CastAt { get; } = DateTime.UtcNow;
}