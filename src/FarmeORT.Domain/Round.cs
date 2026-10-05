using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class Round
{
    private const int MinimumNumber = 1;

    public int Id { get; set; }
    public int Number { get; }
    public IReadOnlyList<Battle> Battles { get; }

    public Round(int number, IEnumerable<Battle> battles)
    {
        if (number < MinimumNumber)
        {
            throw new ValidationException("El número de ronda debe ser mayor que cero.");
        }

        Number = number;
        Battles = battles.ToList().AsReadOnly();
    }
}
