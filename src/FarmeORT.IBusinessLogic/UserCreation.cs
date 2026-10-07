using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public sealed record UserCreation(
    string Name,
    string LastName,
    string Email,
    string Nickname,
    string Password,
    DateTime BirthDate,
    Role Role);
