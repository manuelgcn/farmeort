namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class RegistrationTests
{
    [TestMethod]
    public void NewRegistrationIsAccepted()
    {
        Assert.AreEqual(RegistrationStatus.Accepted, new Registration().Status);
    }

    [TestMethod]
    public void CancelledRegistrationIsCancelled()
    {
        var registration = new Registration();

        registration.Cancel();

        Assert.AreEqual(RegistrationStatus.Cancelled, registration.Status);
    }
}