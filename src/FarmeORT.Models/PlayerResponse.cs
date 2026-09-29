using FarmeORT.Domain;

namespace FarmeORT.Models;

public sealed class PlayerResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }
    public int Elo { get; set; }

    public static PlayerResponse FromEntity(User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        LastName = user.LastName,
        Email = user.Email,
        Nickname = user.Nickname,
        BirthDate = user.BirthDate,
        Elo = user.Elo,
    };
}