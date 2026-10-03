namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class RegistrationTests
{
    [TestMethod]
    public void NewRegistrationIsAccepted()
    {
        Assert.AreEqual(RegistrationStatus.Accepted, new Registration().Status);
    }
}
