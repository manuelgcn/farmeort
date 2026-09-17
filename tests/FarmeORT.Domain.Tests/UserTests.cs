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
}
