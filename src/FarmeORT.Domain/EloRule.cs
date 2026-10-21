using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class EloRule
{
    private const int MinimumNameLength = 3;
    private const int MaximumNameLength = 30;

    private string name = string.Empty;

    public int Id { get; set; }

    public string Name
    {
        get => name;
        set => name = TrimmedWithLengthBetween(value, MinimumNameLength, MaximumNameLength, "El nombre de la regla de ELO");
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
}
