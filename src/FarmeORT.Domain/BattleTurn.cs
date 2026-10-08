namespace FarmeORT.Domain;

public sealed class BattleTurn(int number, User player, Skill skill)
{
    // Para EF Core, que no puede pasar las navegaciones Player y Skill por constructor.
    private BattleTurn()
        : this(0, null!, null!)
    {
    }

    public int Number { get; private set; } = number;
    public User Player { get; private set; } = player;
    public Skill Skill { get; private set; } = skill;
    public DateTime CastAt { get; private set; } = DateTime.UtcNow;
}