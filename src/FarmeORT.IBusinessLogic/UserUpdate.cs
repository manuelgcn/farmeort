using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public sealed record UserUpdate(
    string Name,
    string LastName,
    string Email,
    string Nickname,
    string? Password,
    DateTime BirthDate,
    Role Role);