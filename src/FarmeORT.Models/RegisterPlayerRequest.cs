using FarmeORT.Domain;

namespace FarmeORT.Models;

public sealed class RegisterPlayerRequest
{
    public string Name { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }

    public User ToEntity() => new(Name, LastName, Email, Nickname, Password, BirthDate, Role.Player)
    {
        Elo = User.InitialPlayerElo,
    };
}