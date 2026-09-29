using System.Net.Mail;

using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public string Nickname { get; set; }
    public string Password { get; set; }
    public DateTime BirthDate { get; set; }
    public Role Role { get; set; }
    public int Elo { get; set; }

    public User(
        string name,
        string lastName,
        string email,
        string nickname,
        string password,
        DateTime birthDate,
        Role role)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ValidationException("El nombre es requerido y no puede contener solo espacios.");
        }

        if (lastName is null || lastName.Length < 3 || lastName.Length > 25)
        {
            throw new ValidationException("El apellido debe tener entre 3 y 25 caracteres.");
        }

        if (!MailAddress.TryCreate(email, out var address) || address.Address != email)
        {
            throw new ValidationException("El email debe tener un formato válido.");
        }

        if (nickname is null || nickname.Length < 3 || nickname.Length > 20)
        {
            throw new ValidationException("El nickname debe tener entre 3 y 20 caracteres.");
        }

        if (!nickname.All(char.IsLetterOrDigit))
        {
            throw new ValidationException("El nickname debe contener solo letras y dígitos.");
        }

        if (password is null || password.Length < 15 || password.Length > 25)
        {
            throw new ValidationException("La contraseña debe tener entre 15 y 25 caracteres.");
        }

        if (!password.Any(char.IsUpper) ||
            !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit) ||
            !password.Any(c => char.IsPunctuation(c) || char.IsSymbol(c)))
        {
            throw new ValidationException("La contraseña debe contener al menos una mayúscula, una minúscula, un número y un símbolo.");
        }

        if (birthDate == default)
        {
            throw new ValidationException("La fecha de nacimiento es requerida.");
        }

        var today = DateTime.Today;
        var age = today.Year - birthDate.Year;
        if (birthDate.Date.AddYears(age) > today)
        {
            age--;
        }

        if (age < 13)
        {
            throw new ValidationException("El usuario debe tener al menos 13 años.");
        }

        Name = name;
        LastName = lastName;
        Email = email;
        Nickname = nickname;
        Password = password;
        BirthDate = birthDate;
        Role = role;
    }
}