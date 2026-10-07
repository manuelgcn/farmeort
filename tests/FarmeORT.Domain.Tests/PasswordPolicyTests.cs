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
}
