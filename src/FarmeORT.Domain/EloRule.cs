using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class EloRule
{
    private const int MinimumNameLength = 3;
    private const int MaximumNameLength = 30;
    private const int MinimumKFactor = 0;
    private const int MaximumKFactor = 64;

    private string name = string.Empty;
    private int kFactor;

    public int Id { get; set; }

    public string Name
    {
        get => name;
        set => name = TrimmedWithLengthBetween(value, MinimumNameLength, MaximumNameLength, "El nombre de la regla de ELO");
    }

    public int KFactor
    {
        get => kFactor;
        set
        {
            EnsureKFactorIsInRange(value);

            kFactor = value;
        }
    }

    private static string TrimmedWithLengthBetween(string? value, int minimumLength, int maximumLength, string attribute)
    {
        var trimmedValue = value?.Trim();

        if (trimmedValue is null || trimmedValue.Length < minimumLength || trimmedValue.Length > maximumLength)
        {
            throw new ValidationException($"{attribute} debe tener entre {minimumLength} y {maximumLength} caracteres.");
        }

        return trimmedValue;
    }

    private static void EnsureKFactorIsInRange(int value)
    {
        if (value < MinimumKFactor || value > MaximumKFactor)
        {
            throw new ValidationException(
                $"El factor K de la regla de ELO debe ser un entero entre {MinimumKFactor} y {MaximumKFactor}.");
        }
    }
}
