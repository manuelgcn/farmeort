namespace FarmeORT.Domain;

public sealed class Registration(User player)
{
    // Para EF Core, que no puede pasar la navegación Player por constructor.
    private Registration()
        : this(null!)
    {
    }

    public int Id { get; set; }

    public User Player { get; } = player;

    public RegistrationStatus Status { get; private set; } = RegistrationStatus.Accepted;

    public void Cancel() => Status = RegistrationStatus.Cancelled;

    public void Eliminate() => Status = RegistrationStatus.Eliminated;
}