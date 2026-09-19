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
}
