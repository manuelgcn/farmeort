using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class PlayerSkill
{
    public User Player { get; }
    public Skill Skill { get; }
    public int Level { get; }
    public DateOnly DeclarationDate { get; }

    // Para EF Core: materializa sin validar porque lo guardado ya pasó por el constructor público.
    private PlayerSkill()
    {
        Player = null!;
        Skill = null!;
    }

    public PlayerSkill(User player, Skill skill, int level, DateOnly declarationDate)
    {
        if (player is null || player.Role != Role.Player)
        {
            throw new ValidationException("El repertorio debe pertenecer a un jugador.");
        }

        if (skill is null)
        {
            throw new ValidationException("La skill es requerida.");
        }

        if (!skill.IsActive)
        {
            throw new InactiveSkillException($"La skill {skill.Id} está inactiva y no puede declararse.");
        }

        if (level is < 1 or > 5)
        {
            throw new ValidationException("El nivel de dominio debe estar entre 1 y 5.");
        }

        if (declarationDate == default)
        {
            throw new ValidationException("La fecha de declaración es requerida.");
        }

        if (declarationDate > DateOnly.FromDateTime(DateTime.Today))
        {
            throw new ValidationException("La fecha de declaración no puede ser posterior a hoy.");
        }

        Player = player;
        Skill = skill;
        Level = level;
        DeclarationDate = declarationDate;
    }
}