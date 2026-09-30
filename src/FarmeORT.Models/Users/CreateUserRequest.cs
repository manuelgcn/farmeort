using FarmeORT.Domain;
using FarmeORT.Exceptions;

namespace FarmeORT.Models.Users;

public sealed record CreateUserRequest(
    string? Name,
    string? LastName,
    string? Email,
    string? Nickname,
    string? Password,
    DateTime BirthDate,
    Role? Role)
{
    public User ToEntity() => new(Name!, LastName!, Email!, Nickname!, Password!, BirthDate,
        Role ?? throw new ValidationException("El rol es requerido."));
}