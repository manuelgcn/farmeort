using FarmeORT.Exceptions;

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

    public void Cancel()
    {
        if (Status != RegistrationStatus.Accepted)
        {
            throw new RegistrationCannotBeCancelledException("Solo se puede cancelar una inscripción Aceptada.");
        }

        Status = RegistrationStatus.Cancelled;
    }

    public void Eliminate() => Status = RegistrationStatus.Eliminated;

    public DateOnly RegisteredAt { get; set; } = DateOnly.FromDateTime(DateTime.Today);
}