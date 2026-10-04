using System.Net.Mail;

using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class User
{
    public const int InitialElo = 1200;

    private string name = string.Empty;
    private string lastName = string.Empty;
    private string email = string.Empty;
    private string nickname = string.Empty;
    private string password = string.Empty;
    private DateTime birthDate;
    private Role role;

    public int Id { get; set; }
    public bool IsDeleted { get; private set; }

    public void MarkDeleted() => IsDeleted = true;

    public string Name
    {
        get => name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ValidationException("El nombre es requerido y no puede contener solo espacios.");
            }

            name = value;
        }
    }

    public string LastName
    {
        get => lastName;
        set
        {
            if (value is null || value.Length < 3 || value.Length > 25)
            {
                throw new ValidationException("El apellido debe tener entre 3 y 25 caracteres.");
            }

            lastName = value;
        }
    }

    public string Email
    {
        get => email;
        set
        {
            if (!MailAddress.TryCreate(value, out var address) || address.Address != value)
            {
                throw new ValidationException("El email debe tener un formato válido.");
            }

            email = value;
        }
    }

    public string Nickname
    {
        get => nickname;
        set
        {
            if (value is null || value.Length < 3 || value.Length > 20)
            {
                throw new ValidationException("El nickname debe tener entre 3 y 20 caracteres.");
            }

            if (!value.All(char.IsLetterOrDigit))
            {
                throw new ValidationException("El nickname debe contener solo letras y dígitos.");
            }

            nickname = value;
        }
    }

    public string Password
    {
        get => password;
        set
        {
            if (value is null || value.Length < 15 || value.Length > 25)
            {
                throw new ValidationException("La contraseña debe tener entre 15 y 25 caracteres.");
            }

            if (!value.Any(char.IsUpper) ||
                !value.Any(char.IsLower) ||
                !value.Any(char.IsDigit) ||
                !value.Any(c => char.IsPunctuation(c) || char.IsSymbol(c)))
            {
                throw new ValidationException("La contraseña debe contener al menos una mayúscula, una minúscula, un número y un símbolo.");
            }

            password = value;
        }
    }

    public DateTime BirthDate
    {
        get => birthDate;
        set
        {
            if (value == default)
            {
                throw new ValidationException("La fecha de nacimiento es requerida.");
            }

            var today = DateTime.Today;
            var age = today.Year - value.Year;
            if (value.Date.AddYears(age) > today)
            {
                age--;
            }

            if (age < 13)
            {
                throw new ValidationException("El usuario debe tener al menos 13 años.");
            }

            birthDate = value;
        }
    }

    public Role Role
    {
        get => role;
        set
        {
            if (!Enum.IsDefined(value))
            {
                throw new ValidationException("El rol debe ser válido.");
            }

            role = value;
        }
    }
    public int Elo { get; set; } = InitialElo;

    public User(
        string name,
        string lastName,
        string email,
        string nickname,
        string password,
        DateTime birthDate,
        Role role)
    {
        Name = name;
        LastName = lastName;
        Email = email;
        Nickname = nickname;
        Password = password;
        BirthDate = birthDate;
        Role = role;
    }
}
