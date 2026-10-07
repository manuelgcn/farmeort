using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class RegistrationTests
{
    [TestMethod]
    public void EliminateChangesAcceptedRegistrationAndPreservesPlayer()
    {
        var player = Player();
        var registration = new Registration(player);
        Assert.AreEqual(RegistrationStatus.Accepted, registration.Status);

        registration.Eliminate();

        Assert.AreEqual(RegistrationStatus.Eliminated, registration.Status);
        Assert.AreSame(player, registration.Player);
    }

    [TestMethod]
    public void NewRegistrationIsAccepted()
    {
        Assert.AreEqual(RegistrationStatus.Accepted, new Registration(Player()).Status);
    }

    [TestMethod]
    public void CancelledRegistrationIsCancelled()
    {
        var registration = new Registration(Player());

        registration.Cancel();

        Assert.AreEqual(RegistrationStatus.Cancelled, registration.Status);
    }

    [TestMethod]
    public void RegistrationKeepsItsPlayer()
    {
        var player = Player();

        Assert.AreSame(player, new Registration(player).Player);
    }

    private static User Player() =>
        new("Pedro", "Perez", "pepe@farmeort.uy", "pepe", "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player);
    
    [TestMethod]
    public void FutureRegistrationDateThrows()
    {
        var registration = new Registration(Player());

        DateOnly date = DateOnly.FromDateTime(DateTime.Now.AddDays(1));
        
        Assert.ThrowsExactly<ValidationException>(() => registration.setDate(date));
    }
}