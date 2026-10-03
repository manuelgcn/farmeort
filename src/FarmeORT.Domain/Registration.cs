namespace FarmeORT.Domain;

public sealed class Registration(User player)
{
    public User Player { get; } = player;

    public RegistrationStatus Status { get; private set; } = RegistrationStatus.Accepted;

    public void Cancel() => Status = RegistrationStatus.Cancelled;

    public void Eliminate() => Status = RegistrationStatus.Eliminated;
}
