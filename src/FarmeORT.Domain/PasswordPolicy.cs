using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public static class PasswordPolicy
{
    public static void Validate(string? plaintextPassword)
    {
        if (plaintextPassword is null || plaintextPassword.Length < 15 || plaintextPassword.Length > 25)
        {
            throw new ValidationException("La contraseña debe tener entre 15 y 25 caracteres.");
        }

        if (!plaintextPassword.Any(char.IsUpper) ||
            !plaintextPassword.Any(char.IsLower) ||
            !plaintextPassword.Any(char.IsDigit) ||
            !plaintextPassword.Any(c => char.IsPunctuation(c) || char.IsSymbol(c)))
        {
            throw new ValidationException("La contraseña debe contener al menos una mayúscula, una minúscula, un número y un símbolo.");
        }
    }
}
