using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class UserTests
{
    [TestMethod]
    [DataRow(Role.Player)]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void Role_DefinedValueIsAccepted(Role role)
    {
        var user = ReassignmentUser();
        user.Role = role;
        Assert.AreEqual(role, user.Role);
    }

    [TestMethod]
    public void Role_UndefinedValueIsRejectedWithoutChangingPreviousRole()
    {
        var user = ReassignmentUser();
        var previous = user.Role;
        Assert.ThrowsExactly<ValidationException>(() => user.Role = (Role)99);
        Assert.AreEqual(previous, user.Role);
    }

    [TestMethod]
    [DataRow(nameof(User.Name), null)]
    [DataRow(nameof(User.Name), "")]
    [DataRow(nameof(User.Name), "   ")]
    [DataRow(nameof(User.LastName), "Ab")]
    [DataRow(nameof(User.Email), "invalid")]
    [DataRow(nameof(User.Email), "Juan <juan@example.com>")]
    [DataRow(nameof(User.Nickname), "x")]
    [DataRow(nameof(User.Nickname), "Chopa_123")]
    [DataRow(nameof(User.Password), "short")]
    [DataRow(nameof(User.Password), "validpassword123")]
    public void InvalidStringReassignment_ThrowsAndPreservesPreviousValue(string property, string? value)
    {
        var user = ReassignmentUser();
        Action assign = property switch
        {
            nameof(User.Name) => () => user.Name = value!,
            nameof(User.LastName) => () => user.LastName = value!,
            nameof(User.Email) => () => user.Email = value!,
            nameof(User.Nickname) => () => user.Nickname = value!,
            nameof(User.Password) => () => user.Password = value!,
            _ => throw new InvalidOperationException(),
        };

        Assert.ThrowsExactly<ValidationException>(assign);
        Assert.AreEqual("Juan", user.Name);
        Assert.AreEqual("Ciapessoni", user.LastName);
        Assert.AreEqual("Juan@example.com", user.Email);
        Assert.AreEqual("Chopa123", user.Nickname);
        Assert.AreEqual("ValidPassword#123", user.Password);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void InvalidBirthDateReassignment_ThrowsAndPreservesPreviousValue(bool useDefault)
    {
        var user = ReassignmentUser();

        Assert.ThrowsExactly<ValidationException>(() =>
            user.BirthDate = useDefault ? default : DateTime.Today.AddYears(-12));

        Assert.AreEqual(new DateTime(2000, 1, 1), user.BirthDate);
    }

    [TestMethod]
    public void ValidReassignment_PreservesOriginalStrings()
    {
        var user = ReassignmentUser();

        user.Name = "J";
        user.LastName = "Perez";
        user.Email = "Other@example.com";
        user.Nickname = "Other123";
        user.Password = " ValidPassword#123 ";
        user.BirthDate = new DateTime(2001, 1, 1);

        Assert.AreEqual("J", user.Name);
        Assert.AreEqual("Perez", user.LastName);
        Assert.AreEqual("Other@example.com", user.Email);
        Assert.AreEqual("Other123", user.Nickname);
        Assert.AreEqual(" ValidPassword#123 ", user.Password);
        Assert.AreEqual(new DateTime(2001, 1, 1), user.BirthDate);
    }

    private static User ReassignmentUser() => new(
        "Juan", "Ciapessoni", "Juan@example.com", "Chopa123", "ValidPassword#123",
        new DateTime(2000, 1, 1), Role.Player);

    [TestMethod]
    [DataRow(" ")]
    [DataRow("\t\r\n")]
    public void Constructor_WithWhitespaceName_ThrowsValidationException(string name)
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name, "Ciapessoni", "juan@example.com", "Chopa123", "ValidPassword#123",
            new DateTime(2000, 1, 1), Role.Player));
    }

    [TestMethod]
    [DataRow("Juan <juan@example.com>")]
    [DataRow("<juan@example.com>")]
    public void Constructor_WithNonExactEmail_ThrowsValidationException(string email)
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            "Juan", "Ciapessoni", email, "Chopa123", "ValidPassword#123",
            new DateTime(2000, 1, 1), Role.Player));
    }

    [TestMethod]
    public void Constructor_WithDefaultBirthDate_ThrowsValidationException()
    {
        var exception = Assert.ThrowsExactly<ValidationException>(() => new User(
            "Juan", "Ciapessoni", "juan@example.com", "Chopa123", "ValidPassword#123",
            default, Role.Player));

        Assert.AreEqual("La fecha de nacimiento es requerida.", exception.Message);
    }

    [TestMethod]
    public void Constructor_WithNullName_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: null!,
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: DateTime.Today.AddYears(-20),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithNullLastName_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: null!,
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: DateTime.Today.AddYears(-20),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithNullEmail_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: null!,
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: DateTime.Today.AddYears(-20),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithNullNickname_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: null!,
            password: "ValidPassword#123",
            birthDate: DateTime.Today.AddYears(-20),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithNullPassword_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: null!,
            birthDate: DateTime.Today.AddYears(-20),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithOneCharacterName_SetsName()
    {
        var user = new User(
            name: "J",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: DateTime.Today.AddYears(-20),
            role: Role.Player);

        Assert.AreEqual("J", user.Name);
    }

    [TestMethod]
    public void Constructor_WithEmptyName_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: string.Empty,
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithLastNameShorterThan3Characters_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ci",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithLastNameLongerThan25Characters_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: new string('a', 26),
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithLastNameExactly3Characters_SetsLastName()
    {
        var user = new User(
            name: "Juan",
            lastName: "Cia",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player);

        Assert.AreEqual("Cia", user.LastName);
    }

    [TestMethod]
    public void Constructor_WithLastNameExactly25Characters_SetsLastName()
    {
        var lastName = new string('a', 25);
        var user = new User(
            name: "Juan",
            lastName: lastName,
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player);

        Assert.AreEqual(lastName, user.LastName);
    }

    [TestMethod]
    public void Constructor_WithEmailWithoutAtSymbol_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juanexample.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithEmailWithoutLocalPart_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithEmailWithoutDomain_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithValidEmail_SetsEmail()
    {
        var user = new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player);

        Assert.AreEqual("juan@example.com", user.Email);
    }

    [TestMethod]
    public void Constructor_WithNicknameShorterThan3Characters_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "ab",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithNicknameLongerThan20Characters_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: new string('a', 21),
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithNicknameContainingSpaces_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa 123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithNicknameContainingSpecialCharacters_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa_123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithNicknameExactly3Characters_SetsNickname()
    {
        var user = new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "abc",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player);

        Assert.AreEqual("abc", user.Nickname);
    }

    [TestMethod]
    public void Constructor_WithNicknameExactly20Characters_SetsNickname()
    {
        var nickname = new string('a', 20);
        var user = new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: nickname,
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player);

        Assert.AreEqual(nickname, user.Nickname);
    }

    [TestMethod]
    public void Constructor_WithValidAlphanumericNickname_SetsNickname()
    {
        var user = new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player);

        Assert.AreEqual("Chopa123", user.Nickname);
    }

    [TestMethod]
    public void Constructor_WithPasswordShorterThan15Characters_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPass#1234",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithPasswordLongerThan25Characters_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123456789012",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithPasswordWithoutUppercase_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "validpassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithPasswordWithoutLowercase_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "VALIDPASSWORD#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithPasswordWithoutNumber_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword###",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithPasswordWithoutSymbol_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithPasswordExactly15Characters_SetsPassword()
    {
        var user = new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#1",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player);

        Assert.AreEqual("ValidPassword#1", user.Password);
    }

    [TestMethod]
    public void Constructor_WithPasswordExactly25Characters_SetsPassword()
    {
        var user = new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#12345678901",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player);

        Assert.AreEqual("ValidPassword#12345678901", user.Password);
    }

    [TestMethod]
    public void Constructor_WithValidPassword_SetsPassword()
    {
        var user = new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player);

        Assert.AreEqual("ValidPassword#123", user.Password);
    }

    [TestMethod]
    public void Constructor_WithUserYoungerThan13_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: DateTime.Today.AddYears(-12),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithUserExactly13YearsOld_SetsBirthDate()
    {
        var birthDate = DateTime.Today.AddYears(-13);
        var user = new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: birthDate,
            role: Role.Player);

        Assert.AreEqual(birthDate, user.BirthDate);
    }

    [TestMethod]
    public void Constructor_WithUserTurning13Tomorrow_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: DateTime.Today.AddYears(-13).AddDays(1),
            role: Role.Player));
    }

    [TestMethod]
    public void Constructor_WithUserWhoTurned13Yesterday_SetsBirthDate()
    {
        var birthDate = DateTime.Today.AddYears(-13).AddDays(-1);
        var user = new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: birthDate,
            role: Role.Player);

        Assert.AreEqual(birthDate, user.BirthDate);
    }

    [TestMethod]
    public void Constructor_WithUserOlderThan13_SetsBirthDate()
    {
        var birthDate = DateTime.Today.AddYears(-14);
        var user = new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: "juan@example.com",
            nickname: "Chopa123",
            password: "ValidPassword#123",
            birthDate: birthDate,
            role: Role.Player);

        Assert.AreEqual(birthDate, user.BirthDate);
    }
}