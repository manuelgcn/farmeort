using System.Numerics;

using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class Tournament
{
    private string name;
    private string code;
    private int capacity;
    private List<int> requiredSkillIds;

    public int Id { get; set; }

    public string Name
    {
        get => name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ValidationException("El nombre no puede ser vacio");
            }

            if (value.Length < 5 || value.Length > 60)
            {
                throw new ValidationException("El nombre debe contener entre 5 y 60 caracteres.");
            }

            name = value;
        }
    }

    public string Code
    {
        get => code;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ValidationException("El código del torneo es requerido.");
            }

            if (!value.All(char.IsLetterOrDigit))
            {
                throw new ValidationException("El código del torneo debe ser alfanumérico.");
            }

            if (value.Length < 5 || value.Length > 20)
            {
                throw new ValidationException("El código del torneo debe tener entre 5 y 20 caracteres.");
            }

            code = value;
        }
    }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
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
            if (value.Count > 2)
            {
                throw new ValidationException("La lista de skills obligatorias deben ser hasta 2 incluido.");
            }

            requiredSkillIds = value;
        }
    }

    public List<Registration> Registrations { get; set; }
    public int? ChampionId { get; set; }
}