using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class Round
{
    private const int MinimumNumber = 1;

    private readonly List<Battle> battles = [];

    // Para EF Core, que no puede pasar las batallas por constructor.
    private Round()
    {
    }

    public int Id { get; set; }
    public int Number { get; private set; }
    public IReadOnlyList<Battle> Battles => battles.AsReadOnly();

    public Round(int number, IEnumerable<Battle> battles)
    {
        if (number < MinimumNumber)
        {
            throw new ValidationException("El número de ronda debe ser mayor que cero.");
        }

        if (battles is null)
        {
            throw new ValidationException("La colección de batallas de la ronda es requerida.");
        }

        Number = number;
        this.battles.AddRange(battles);
        if (Battles.Count == 0)
        {
            throw new ValidationException("La ronda debe contener al menos una batalla.");
        }

        if (Battles.Any(battle => battle is null))
        {
            throw new ValidationException("Las batallas de la ronda no pueden ser nulas.");
        }
    }
}