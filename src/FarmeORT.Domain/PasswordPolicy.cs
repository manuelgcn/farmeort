using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public static class PasswordPolicy
{
    public static void Validate(string? plaintextPassword)
    {
        if (plaintextPassword is null)
        {
            throw new ValidationException("La contraseña debe tener entre 15 y 25 caracteres.");
        }
    }
}
