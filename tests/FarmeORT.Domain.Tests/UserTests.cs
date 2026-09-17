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
}
