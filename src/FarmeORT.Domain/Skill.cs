using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class Skill
{
    private string code = string.Empty;
    private string name = string.Empty;

    public string Code
    {
        get => code;
        set
        {
            if (value is null || value.Length is < 5 or > 20)
            {
                throw new ValidationException("El código de la skill debe tener entre 5 y 20 caracteres.");
            }

            if (!value.All(char.IsLetterOrDigit))
            {
                throw new ValidationException("El código de la skill debe ser alfanumérico, sin espacios ni símbolos.");
            }

            code = value;
        }
    }

    public string Name
    {
        get => name;
        set
        {
            if (value is null || value.Length is < 3 or > 40)
            {
                throw new ValidationException("El nombre de la skill debe tener entre 3 y 40 caracteres.");
            }

            name = value;
        }
    }
}