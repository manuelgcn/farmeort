using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class EloRule
{
    private const int MinimumNameLength = 3;

    private string name = string.Empty;

    public int Id { get; set; }

    public string Name
    {
        get => name;
        set
        {
            var trimmedName = value?.Trim();

            if (trimmedName is null || trimmedName.Length < MinimumNameLength)
            {
                throw new ValidationException($"El nombre de la regla de ELO debe tener al menos {MinimumNameLength} caracteres.");
            }

            name = trimmedName;
        }
    }
}
