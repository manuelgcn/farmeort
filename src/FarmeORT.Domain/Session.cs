namespace FarmeORT.Domain;

public sealed class Session(string token, User user)
{
    public string Token { get; } = token;
    public User User { get; } = user;
}
