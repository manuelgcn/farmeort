using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;

namespace FarmeORT.Models.Users;

public sealed record UpdateUserRequest(
    string? Name,
    string? LastName,
    string? Email,
    string? Nickname,
    string? Password,
    DateTime BirthDate,
    Role? Role)
{
    public UserUpdate ToUpdate() => new(Name!, LastName!, Email!, Nickname!, Password, BirthDate,
        Role ?? throw new ValidationException("El rol es requerido."));
}