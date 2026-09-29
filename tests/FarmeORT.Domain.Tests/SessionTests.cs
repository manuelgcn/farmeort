namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class SessionTests
{
    [TestMethod]
    public void Constructor_PreservesTokenAndExactUser()
    {
        var user = new User("Juan", "Perez", "Juan@example.com", "Juan123", "ValidPassword#123",
            new DateTime(2000, 1, 1), Role.Player);

        var session = new Session("AbC123", user);

        Assert.AreEqual("AbC123", session.Token);
        Assert.AreSame(user, session.User);
    }
}
