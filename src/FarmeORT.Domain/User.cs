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
        if (string.IsNullOrEmpty(name))
        {
            throw new ValidationException("Name must not be empty.");
        }

        if (lastName is null || lastName.Length < 3 || lastName.Length > 25)
        {
            throw new ValidationException("LastName must contain between 3 and 25 characters.");
        }

        if (!MailAddress.TryCreate(email, out _))
        {
            throw new ValidationException("Email must have a valid format.");
        }

        if (nickname is null || nickname.Length < 3 || nickname.Length > 20)
        {
            throw new ValidationException("Nickname must contain between 3 and 20 characters.");
        }

        if (!nickname.All(char.IsLetterOrDigit))
        {
            throw new ValidationException("Nickname must contain only letters and digits.");
        }

        if (password is null || password.Length < 15 || password.Length > 25)
        {
            throw new ValidationException("Password must contain between 15 and 25 characters.");
        }

        if (!password.Any(char.IsUpper) ||
            !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit) ||
            !password.Any(c => char.IsPunctuation(c) || char.IsSymbol(c)))
        {
            throw new ValidationException("Password must contain at least one uppercase letter, lowercase letter, number, and symbol.");
        }

        var today = DateTime.Today;
        var age = today.Year - birthDate.Year;
        if (birthDate.Date.AddYears(age) > today)
        {
            age--;
        }

        if (age < 13)
        {
            throw new ValidationException("User must be at least 13 years old.");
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
