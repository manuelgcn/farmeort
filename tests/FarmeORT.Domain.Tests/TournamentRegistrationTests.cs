using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class TournamentRegistrationTests
{
    [TestMethod]
    public void RegisterAddsAcceptedRegistrationForThePlayer()
    {
        var tournament = OpenTournament();
        var player = Player(1);

        var registration = tournament.Register(player, [], DateOnly.FromDateTime(DateTime.Today));

        Assert.AreSame(player, registration.Player);
        Assert.AreEqual(RegistrationStatus.Accepted, registration.Status);
        CollectionAssert.AreEqual(new List<Registration> { registration }, tournament.Registrations);
    }

    [TestMethod]
    [DataRow(TournamentStatus.InProgress)]
    [DataRow(TournamentStatus.Cancelled)]
    [DataRow(TournamentStatus.Finished)]
    public void RegisterInTournamentThatIsNotOpenThrows(TournamentStatus status)
    {
        var tournament = OpenTournament();
        tournament.Status = status;

        Assert.ThrowsExactly<TournamentNotOpenException>(() => tournament.Register(Player(1), [], DateOnly.FromDateTime(DateTime.Today)));
        Assert.IsEmpty(tournament.Registrations);
    }

    [TestMethod]
    public void RegisterPlayerWithAcceptedRegistrationThrows()
    {
        var tournament = OpenTournament();
        tournament.Register(Player(1), [], DateOnly.FromDateTime(DateTime.Today));

        Assert.ThrowsExactly<PlayerAlreadyRegisteredException>(() => tournament.Register(Player(1), [], DateOnly.FromDateTime(DateTime.Today)));
        Assert.HasCount(1, tournament.Registrations);
    }

    [TestMethod]
    public void RegisterAfterCancellingOwnRegistrationAddsNewOne()
    {
        var tournament = OpenTournament();
        tournament.Register(Player(1), [], DateOnly.FromDateTime(DateTime.Today)).Cancel();

        var registration = tournament.Register(Player(1), [], DateOnly.FromDateTime(DateTime.Today));

        Assert.AreEqual(RegistrationStatus.Accepted, registration.Status);
        Assert.HasCount(2, tournament.Registrations);
    }

    [TestMethod]
    public void RegisterWithoutMandatorySkillsThrowsNamingTheMissingOnes()
    {
        var tournament = OpenTournament();
        tournament.RequiredSkillIds = [3, 5];

        var exception = Assert.ThrowsExactly<MandatorySkillsNotDeclaredException>(
            () => tournament.Register(Player(1), [3, 7], DateOnly.FromDateTime(DateTime.Today)));

        StringAssert.EndsWith(exception.Message, ": 5.");
        Assert.IsEmpty(tournament.Registrations);
    }

    [TestMethod]
    public void RegisterWhenAcceptedRegistrationsReachCapacityThrows()
    {
        var tournament = OpenTournament(capacity: 4);
        RegisterPlayers(tournament, 1, 2, 3, 4);

        Assert.ThrowsExactly<TournamentCapacityReachedException>(() => tournament.Register(Player(5), [], DateOnly.FromDateTime(DateTime.Today)));
        Assert.HasCount(4, tournament.Registrations);
    }

    [TestMethod]
    public void CancelledRegistrationsDoNotTakeUpCapacity()
    {
        var tournament = OpenTournament(capacity: 4);
        RegisterPlayers(tournament, 1, 2, 3, 4);
        tournament.Registrations[0].Cancel();

        var registration = tournament.Register(Player(5), [], DateOnly.FromDateTime(DateTime.Today));

        Assert.AreEqual(RegistrationStatus.Accepted, registration.Status);
    }

    [TestMethod]
    public void CancelRegistrationCancelsThePlayersOwnRegistration()
    {
        var tournament = OpenTournament();
        var player = Player(1);
        tournament.Register(player, [], DateOnly.FromDateTime(DateTime.Today)).Id = 7;

        var registration = tournament.CancelRegistration(7, player);

        Assert.AreEqual(RegistrationStatus.Cancelled, registration.Status);
        Assert.AreSame(tournament.Registrations[0], registration);
    }

    [TestMethod]
    public void CancelUnknownRegistrationThrows()
    {
        var tournament = OpenTournament();

        Assert.ThrowsExactly<RegistrationNotFoundException>(() => tournament.CancelRegistration(99, Player(1)));
    }

    [TestMethod]
    public void CancelRegistrationOfAnotherPlayerThrows()
    {
        var tournament = OpenTournament();
        var registration = tournament.Register(Player(1), [], DateOnly.FromDateTime(DateTime.Today));
        registration.Id = 7;

        Assert.ThrowsExactly<NotRegistrationOwnerException>(() => tournament.CancelRegistration(7, Player(2)));
        Assert.AreEqual(RegistrationStatus.Accepted, registration.Status);
    }

    [TestMethod]
    [DataRow(TournamentStatus.InProgress)]
    [DataRow(TournamentStatus.Finished)]
    public void CancelRegistrationWhenTournamentIsNotOpenThrows(TournamentStatus status)
    {
        var tournament = OpenTournament();
        var player = Player(1);
        var registration = tournament.Register(player, [], DateOnly.FromDateTime(DateTime.Today));
        registration.Id = 7;
        tournament.Status = status;

        Assert.ThrowsExactly<TournamentNotOpenException>(() => tournament.CancelRegistration(7, player));
        Assert.AreEqual(RegistrationStatus.Accepted, registration.Status);
    }

    [TestMethod]
    public void CancelRegistrationThatIsAlreadyCancelledThrows()
    {
        var tournament = OpenTournament();
        var player = Player(1);
        var registration = tournament.Register(player, [], DateOnly.FromDateTime(DateTime.Today));
        registration.Id = 7;
        registration.Cancel();

        Assert.ThrowsExactly<RegistrationCannotBeCancelledException>(() => tournament.CancelRegistration(7, player));
    }

    private static void RegisterPlayers(Tournament tournament, params int[] playerIds)
    {
        foreach (var playerId in playerIds)
        {
            tournament.Register(Player(playerId), [], DateOnly.FromDateTime(DateTime.Today));
        }
    }

    private static Tournament OpenTournament(int capacity = 4) =>
        new() { Capacity = capacity, Status = TournamentStatus.Open };

    private static User Player(int id) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player)
        {
            Id = id,
        };
}