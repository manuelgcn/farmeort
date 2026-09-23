using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class Skill
{
    private const int MinimumCodeLength = 5;
    private const int MaximumCodeLength = 20;
    private const int MinimumNameLength = 3;
    private const int MaximumNameLength = 40;

    private string code = string.Empty;
    private string name = string.Empty;
    private string description = string.Empty;

    public string Code
    {
        get => code;
        set
        {
            EnsureLengthIsBetween(value, MinimumCodeLength, MaximumCodeLength, "El código de la skill");
            EnsureIsAlphanumeric(value);

            code = value;
        }
    }

    public string Name
    {
        get => name;
        set
        {
            EnsureLengthIsBetween(value, MinimumNameLength, MaximumNameLength, "El nombre de la skill");

            name = value;
        }
    }

    public string Description
    {
        get => description;
        set
        {
            if (value is null || value.Length < 20 || value.Length > 300)
            {
                throw new ValidationException("La descripción de la skill debe tener entre 20 y 300 caracteres.");
            }

            description = value;
        }
    }

    private static void EnsureLengthIsBetween(string value, int minimumLength, int maximumLength, string attribute)
    {
        if (value is null || value.Length < minimumLength || value.Length > maximumLength)
        {
            throw new ValidationException($"{attribute} debe tener entre {minimumLength} y {maximumLength} caracteres.");
        }
    }

    private static void EnsureIsAlphanumeric(string value)
    {
        if (!value.All(char.IsLetterOrDigit))
        {
            throw new ValidationException("El código de la skill debe ser alfanumérico, sin espacios ni símbolos.");
        }
    }
}