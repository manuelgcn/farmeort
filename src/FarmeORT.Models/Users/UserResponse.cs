using FarmeORT.Domain;

namespace FarmeORT.Models.Users;

public sealed record UserResponse(
    int Id,
    string Name,
    string LastName,
    string Email,
    string Nickname,
    DateTime BirthDate,
    Role Role,
    int Elo)
{
    public static UserResponse FromEntity(User user) => new(
        user.Id, user.Name, user.LastName, user.Email, user.Nickname, user.BirthDate, user.Role, user.Elo);
}