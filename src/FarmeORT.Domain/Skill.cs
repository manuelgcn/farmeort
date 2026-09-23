using System.Diagnostics.CodeAnalysis;

using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class Skill
{
    private const int MinimumCodeLength = 5;
    private const int MaximumCodeLength = 20;
    private const int MinimumNameLength = 3;
    private const int MaximumNameLength = 40;
    private const int MinimumDescriptionLength = 20;
    private const int MaximumDescriptionLength = 300;
    private const int MinimumDifficulty = 1;
    private const int MaximumDifficulty = 5;

    private string code = string.Empty;
    private string name = string.Empty;
    private string description = string.Empty;
    private SkillCategory category;
    private int difficulty;

    public string Code
    {
        get => code;
        set
        {
            var trimmedCode = value?.Trim();
            EnsureLengthIsBetween(trimmedCode, MinimumCodeLength, MaximumCodeLength, "El código de la skill");
            EnsureIsAlphanumeric(trimmedCode);

            code = trimmedCode;
        }
    }

    public string Name
    {
        get => name;
        set
        {
            var trimmedName = value?.Trim();
            EnsureLengthIsBetween(trimmedName, MinimumNameLength, MaximumNameLength, "El nombre de la skill");

            name = trimmedName;
        }
    }

    public string Description
    {
        get => description;
        set
        {
            var trimmedDescription = value?.Trim();
            EnsureLengthIsBetween(
                trimmedDescription,
                MinimumDescriptionLength,
                MaximumDescriptionLength,
                "La descripción de la skill");

            description = trimmedDescription;
        }
    }

    public SkillCategory Category
    {
        get => category;
        set
        {
            EnsureCategoryIsInCatalog(value);

            category = value;
        }
    }

    public int Difficulty
    {
        get => difficulty;
        set
        {
            EnsureDifficultyIsInRange(value);

            difficulty = value;
        }
    }

    public bool IsActive { get; private set; } = true;

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private static void EnsureLengthIsBetween([NotNull] string? value, int minimumLength, int maximumLength, string attribute)
    {
        if (value is null || value.Length < minimumLength || value.Length > maximumLength)
        {
            throw new ValidationException($"{attribute} debe tener entre {minimumLength} y {maximumLength} caracteres.");
        }
    }

    private static void EnsureIsAlphanumeric(string value)
    {
        if (!value.All(char.IsLetterOrDigit))
        {
            throw new ValidationException("El código de la skill debe ser alfanumérico, sin espacios ni símbolos.");
        }
    }

    private static void EnsureCategoryIsInCatalog(SkillCategory value)
    {
        if (!Enum.IsDefined(value))
        {
            throw new ValidationException("La categoría de la skill es requerida: Gestual, Vocal, Baile o Meme.");
        }
    }

    private static void EnsureDifficultyIsInRange(int value)
    {
        if (value < MinimumDifficulty || value > MaximumDifficulty)
        {
            throw new ValidationException(
                $"La dificultad de la skill debe ser un entero entre {MinimumDifficulty} y {MaximumDifficulty}.");
        }
    }
}