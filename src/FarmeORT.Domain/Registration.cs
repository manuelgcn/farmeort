namespace FarmeORT.Domain;

public sealed class Registration
{
    public RegistrationStatus Status { get; private set; } = RegistrationStatus.Accepted;

    public void Cancel() => Status = RegistrationStatus.Cancelled;
}