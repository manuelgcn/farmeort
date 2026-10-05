namespace FarmeORT.Domain;

public sealed class Round
{
    public int Id { get; set; }
    public int Number { get; }
    public IReadOnlyList<Battle> Battles { get; }

    public Round(int number, IEnumerable<Battle> battles)
    {
        Number = number;
        Battles = battles.ToList().AsReadOnly();
    }
}
