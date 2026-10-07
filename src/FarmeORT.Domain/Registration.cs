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
    
    public DateOnly RegisteredAt { get; private set; }

    public void setDate(DateOnly date)
    {
        if (date > DateOnly.FromDateTime(DateTime.Now))
        {
            throw new ValidationException("La fecha de inscripción no puede ser futura.");
        }
        RegisteredAt = date;
    }
}