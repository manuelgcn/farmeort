using System.Numerics;

using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class Tournament
{
    private const int MinimumCodeLength = 5;
    private const int MaximumCodeLength = 20;
    private const int MinimumNameLength = 5;
    private const int MaximumNameLength = 60;
    private const int MinimumDescriptionLength = 20;
    private const int MaximumDescriptionLength = 500;
    private const int MinimumCapacity = 4;
    private const int MaximumCapacity = 64;
    private const int MaximumRequiredSkills = 2;
    private const int MinimumSuspensionReasonLength = 10;
    private const int MaximumSuspensionReasonLength = 200;

    private string name = string.Empty;
    private string code = string.Empty;
    private string description = string.Empty;
    private int capacity;
    private List<int> requiredSkillIds = [];
    private readonly List<Round> rounds = [];

    public int Id { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();

    public string Name
    {
        get => name;
        set => name = TrimmedWithLengthBetween(value, MinimumNameLength, MaximumNameLength, "El nombre del torneo");
    }

    public string Code
    {
        get => code;
        set
        {
            var trimmedCode = TrimmedWithLengthBetween(value, MinimumCodeLength, MaximumCodeLength, "El código del torneo");

            if (!trimmedCode.All(char.IsLetterOrDigit))
            {
                throw new ValidationException("El código del torneo debe ser alfanumérico, sin espacios ni símbolos.");
            }

            code = trimmedCode;
        }
    }

    public string Description
    {
        get => description;
        set => description = TrimmedWithLengthBetween(
            value,
            MinimumDescriptionLength,
            MaximumDescriptionLength,
            "La descripción del torneo");
    }

    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public TournamentStatus Status { get; set; }
    public int OrganizerId { get; set; }
    public int EloRuleId { get; set; }
    public EloRule EloRule { get; set; } = null!;

    public int Capacity
    {
        get => capacity;
        set
        {
            if (value < MinimumCapacity || value > MaximumCapacity)
            {
                throw new ValidationException(
                    $"El cupo del torneo debe estar entre {MinimumCapacity} y {MaximumCapacity}.");
            }

            if (!BitOperations.IsPow2(value))
            {
                throw new ValidationException("El cupo del torneo debe ser una potencia de 2 (4, 8, 16, 32 o 64).");
            }

            if (value < AcceptedRegistrationsCount)
            {
                throw new TournamentCapacityBelowRegistrationsException(
                    $"El cupo no puede ser menor que las {AcceptedRegistrationsCount} inscripciones Aceptadas del torneo.");
            }

            capacity = value;
        }
    }

    public List<int> RequiredSkillIds
    {
        get => requiredSkillIds;
        set
        {
            if (value is null)
            {
                throw new ValidationException("La lista de skills obligatorias del torneo es requerida.");
            }

            if (value.Count > MaximumRequiredSkills)
            {
                throw new ValidationException(
                    $"El torneo puede tener como máximo {MaximumRequiredSkills} skills obligatorias.");
            }

            if (value.Distinct().Count() != value.Count)
            {
                throw new ValidationException("El torneo no puede repetir una skill obligatoria.");
            }

            requiredSkillIds = value;
        }
    }

    public List<Registration> Registrations { get; } = [];
    public int? ChampionId { get; set; }

    private int AcceptedRegistrationsCount => Registrations.Count(r => r.Status == RegistrationStatus.Accepted);

    public bool IsFull => AcceptedRegistrationsCount == Capacity;

    public bool HasUnresolvedBattles => UnresolvedBattles.Any();

    private IEnumerable<Battle> UnresolvedBattles => rounds.SelectMany(round => round.Battles)
        .Where(battle => battle.Status is BattleStatus.Pending or BattleStatus.InArbitration);

    public void EnsureOrganizedBy(int userId)
    {
        if (OrganizerId != userId)
        {
            throw new NotTournamentOrganizerException(
                $"Solo el organizador del torneo {Id} puede realizar esta operación.");
        }
    }

    // Se expone por método hasta mapear las rondas, para evitar que EF las descubra por convención.
    public IReadOnlyList<Round> GetRounds() => rounds.AsReadOnly();

    public Round AddRound(IEnumerable<Battle> battles)
    {
        var round = new Round(rounds.Count + 1, battles);
        var playerIds = round.Battles.SelectMany(battle => battle.Participants)
            .Select(participant => participant.Registration.Player.Id).ToList();
        if (playerIds.Distinct().Count() != playerIds.Count)
        {
            throw new RoundParticipantRepeatedException("Un jugador no puede participar en más de una batalla de la ronda.");
        }

        if (round.Battles.SelectMany(battle => battle.Participants)
            .Any(participant => !Registrations.Contains(participant.Registration)))
        {
            throw new ValidationException("Todas las inscripciones de la ronda deben pertenecer al torneo.");
        }

        rounds.Add(round);

        return round;
    }

    public void EnsureIsOpen()
    {
        if (Status != TournamentStatus.Open)
        {
            throw new TournamentNotOpenException("Solo se puede modificar un torneo Abierto.");
        }
    }

    // La regla "inicio no anterior a hoy" es solo del alta (letra 2.3).
    public void EnsureStartDateIsNotPast()
    {
        if (StartDate < DateOnly.FromDateTime(DateTime.Today))
        {
            throw new ValidationException("La fecha de inicio del torneo no puede ser anterior a hoy.");
        }
    }

    public Round Start(IEnumerable<Battle> battles)
    {
        EnsureIsOpen();
        if (!IsFull)
        {
            throw new TournamentCapacityNotFilledException("Las inscripciones Aceptadas deben completar el cupo del torneo.");
        }

        var round = AddRound(battles);
        Status = TournamentStatus.InProgress;
        return round;
    }

    public void Finish()
    {
        if (Status != TournamentStatus.InProgress)
        {
            throw new TournamentNotInProgressException("Solo se puede finalizar un torneo En curso.");
        }

        if (HasUnresolvedBattles)
        {
            throw new TournamentHasUnresolvedBattlesException("No se puede finalizar un torneo con batallas sin resolver.");
        }

        var survivors = Registrations.Where(registration => registration.Status == RegistrationStatus.Accepted).ToList();
        if (survivors.Count > 1)
        {
            throw new TournamentRoundsMissingException("Faltan rondas: debe quedar una única inscripción Aceptada para finalizar.");
        }

        if (survivors.Count == 0)
        {
            throw new TournamentHasNoSurvivorException("No se puede finalizar un torneo sin una inscripción Aceptada sobreviviente.");
        }

        ChampionId = survivors[0].Player.Id;
        Status = TournamentStatus.Finished;
    }

    public string? SuspensionReason { get; private set; }

    public void Suspend(string? reason)
    {
        if (Status != TournamentStatus.InProgress)
        {
            throw new TournamentNotInProgressException("Solo se puede suspender un torneo En curso.");
        }

        SuspensionReason = TrimmedWithLengthBetween(
            reason,
            MinimumSuspensionReasonLength,
            MaximumSuspensionReasonLength,
            "El motivo de la suspensión");
        Status = TournamentStatus.Suspended;
    }

    public void Resume()
    {
        if (Status != TournamentStatus.Suspended)
        {
            throw new TournamentNotSuspendedException("Solo se puede reanudar un torneo Suspendido.");
        }

        SuspensionReason = null;
        Status = TournamentStatus.InProgress;
    }

    public void EnsureIsNotSuspended(string operation)
    {
        if (Status != TournamentStatus.Suspended)
        {
            return;
        }

        throw new TournamentSuspendedException(
            $"No se puede {operation} mientras el torneo está Suspendido.{SuspensionReasonSentence}");
    }

    // El motivo se guarda tal cual; al citarlo se le quita el punto final para no terminar en "..".
    public string SuspensionReasonSentence =>
        string.IsNullOrWhiteSpace(SuspensionReason) ? string.Empty : $" Motivo: {SuspensionReason.TrimEnd('.')}.";

    public void Cancel()
    {
        if (Status is TournamentStatus.Finished or TournamentStatus.Cancelled)
        {
            throw new TournamentCannotBeCancelledException("Solo se puede cancelar un torneo Abierto, En curso o Suspendido.");
        }

        Status = TournamentStatus.Cancelled;
        SuspensionReason = null;

        // Las Eliminadas y las batallas Finalizadas quedan como historia.
        foreach (var registration in Registrations.Where(r => r.Status == RegistrationStatus.Accepted))
        {
            registration.Cancel();
        }

        foreach (var battle in UnresolvedBattles)
        {
            battle.Cancel();
        }
    }

    public Registration Register(User player, IEnumerable<int> declaredSkillIds)
    {
        if (Status != TournamentStatus.Open)
        {
            throw new TournamentNotOpenException("Solo se puede inscribir a un torneo Abierto.");
        }

        if (Registrations.Any(r => r.Status == RegistrationStatus.Accepted && r.Player.Id == player.Id))
        {
            throw new PlayerAlreadyRegisteredException($"El jugador {player.Nickname} ya está inscripto en el torneo.");
        }

        var missingSkillIds = RequiredSkillIds.Except(declaredSkillIds).ToList();
        if (missingSkillIds.Count > 0)
        {
            throw new MandatorySkillsNotDeclaredException(
                $"Faltan en el repertorio del jugador las skills obligatorias del torneo con id: {string.Join(", ", missingSkillIds)}.");
        }

        if (AcceptedRegistrationsCount >= Capacity)
        {
            throw new TournamentCapacityReachedException($"El torneo ya tiene cubierto su cupo de {Capacity} jugadores.");
        }

        var registration = new Registration(player);
        Registrations.Add(registration);

        return registration;
    }

    public Registration CancelRegistration(int registrationId, User player)
    {
        var registration = Registrations.FirstOrDefault(r => r.Id == registrationId)
            ?? throw new RegistrationNotFoundException(
                $"No existe una inscripción con id {registrationId} en el torneo {Id}.");

        if (registration.Player.Id != player.Id)
        {
            throw new NotRegistrationOwnerException($"La inscripción {registrationId} pertenece a otro jugador.");
        }

        if (Status != TournamentStatus.Open)
        {
            throw new TournamentNotOpenException("Solo se puede cancelar una inscripción mientras el torneo está Abierto.");
        }
        registration.Cancel();

        return registration;
    }

    // Las fechas se validan entre sí acá; "inicio no anterior a hoy" es una regla del alta.
    public void SetDates(DateOnly startDate, DateOnly endDate)
    {
        if (endDate <= startDate)
        {
            throw new ValidationException("La fecha de fin del torneo debe ser posterior a la de inicio.");
        }

        StartDate = startDate;
        EndDate = endDate;
    }

    private static string TrimmedWithLengthBetween(string? value, int minimumLength, int maximumLength, string attribute)
    {
        var trimmedValue = value?.Trim();

        if (trimmedValue is null || trimmedValue.Length < minimumLength || trimmedValue.Length > maximumLength)
        {
            throw new ValidationException($"{attribute} debe tener entre {minimumLength} y {maximumLength} caracteres.");
        }

        return trimmedValue;
    }
}