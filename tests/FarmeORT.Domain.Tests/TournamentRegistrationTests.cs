namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class TournamentRegistrationTests
{
    [TestMethod]
    public void RegisterAddsAcceptedRegistrationForThePlayer()
    {
        var tournament = OpenTournament();
        var player = Player(1);

        var registration = tournament.Register(player, []);

        Assert.AreSame(player, registration.Player);
        Assert.AreEqual(RegistrationStatus.Accepted, registration.Status);
        CollectionAssert.AreEqual(new List<Registration> { registration }, tournament.Registrations);
    }

    private static Tournament OpenTournament(int capacity = 4) =>
        new() { Capacity = capacity, Status = TournamentStatus.Open };

    private static User Player(int id) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player)
        {
            Id = id,
        };
}
