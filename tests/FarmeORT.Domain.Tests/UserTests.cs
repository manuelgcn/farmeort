using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class UserTests
{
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
}
