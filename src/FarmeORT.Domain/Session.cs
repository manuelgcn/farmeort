namespace FarmeORT.Domain;

public sealed class Session(string token, User user)
{
    // Para EF Core, que no puede pasar la navegación User por constructor.
    private Session()
        : this(string.Empty, null!)
    {
    }

    public string Token { get; } = token;
    public User User { get; } = user;
}