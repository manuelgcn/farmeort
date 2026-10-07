using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class PasswordPolicyTests
{
    [TestMethod]
    public void NullPlaintextThrowsExistingLengthMessage()
    {
        var error = Assert.ThrowsExactly<ValidationException>(() => PasswordPolicy.Validate(null));
        Assert.AreEqual("La contraseña debe tener entre 15 y 25 caracteres.", error.Message);
    }
    [TestMethod]
    public void PasswordShorterThan15Characters_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => PasswordPolicy.Validate("ValidPass#1234"));
    }
    [TestMethod]
    public void PasswordLongerThan25Characters_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => PasswordPolicy.Validate("ValidPassword#1234567890123"));
    }
    [TestMethod]
    public void PasswordWithoutUppercase_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => PasswordPolicy.Validate("validpassword#123"));
    }
    [TestMethod]
    public void PasswordWithoutLowercase_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => PasswordPolicy.Validate("VALIDPASSWORD#123"));
    }
    [TestMethod]
    public void PasswordWithoutNumber_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => PasswordPolicy.Validate("ValidPassword###"));
    }
    [TestMethod]
    public void PasswordWithoutSymbol_ThrowsValidationException()
    {
        Assert.ThrowsExactly<ValidationException>(() => PasswordPolicy.Validate("ValidPassword123"));
    }
    [TestMethod]
    public void PasswordExactly15CharactersIsAccepted()
    {
        Assert.AreEqual(15, "ValidPassword#1".Length);
        PasswordPolicy.Validate("ValidPassword#1");
    }
    [TestMethod]
    public void PasswordExactly25CharactersIsAccepted()
    {
        Assert.AreEqual(25, "ValidPassword#12345678901".Length);
        PasswordPolicy.Validate("ValidPassword#12345678901");
    }
    [TestMethod]
    public void ValidPasswordIsAccepted()
    {
        PasswordPolicy.Validate("ValidPassword#123");
    }

    [TestMethod]
    [DataRow(" ValidPassword#123 ")]
    [DataRow("ValidPassword+123")]
    [DataRow("Ábcdefghijklmn#١")]
    public void WhitespaceUnicodeAndSymbolsFollowExistingCharacterRules(string plaintext)
    {
        PasswordPolicy.Validate(plaintext);
    }

}