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

    private string name;
    private string code;
    private string description = string.Empty;
    private int capacity;
    private List<int> requiredSkillIds = [];

    public int Id { get; set; }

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

    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public TournamentStatus Status { get; set; }
    public int OrganizerId { get; set; }

    public int Capacity
    {
        get => capacity;
        set
        {
            if (value < 4 || value > 64)
            {
                throw new ValidationException("Los cupos deben ser un valor entre 4 y 64");
            }

            if (!BitOperations.IsPow2(value))
            {
                throw new ValidationException("El cupo del torneo debe ser una potencia de 2 (4, 8, 16, 32 o 64).");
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

            if (value.Count > 2)
            {
                throw new ValidationException("La lista de skills obligatorias deben ser hasta 2 incluido.");
            }

            requiredSkillIds = value;
        }
    }

    public List<Registration> Registrations { get; } = [];
    public int? ChampionId { get; set; }

    public void SetDates(DateTime startDate, DateTime endDate)
    {
        if (startDate.Date < DateTime.Today)
        {
            throw new ValidationException("La fecha de inicio del torneo no puede ser anterior a hoy.");
        }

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