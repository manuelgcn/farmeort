using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class RegistrationServiceTests
{
    private const int TournamentId = 1;

    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly Mock<IPlayerSkillRepository> repertoire = new();
    private readonly Mock<TimeProvider> clock = new();
    private readonly RegistrationService service;

    // La zona del servidor queda fija en la de Montevideo (UTC-3, sin horario de verano) para no depender del runner.
    public RegistrationServiceTests()
    {
        clock.Setup(c => c.LocalTimeZone).Returns(
            TimeZoneInfo.CreateCustomTimeZone("Montevideo", TimeSpan.FromHours(-3), "Montevideo", "Montevideo"));
        service = new RegistrationService(tournaments.Object, repertoire.Object, clock.Object);
    }

    [TestMethod]
    public void RegisterWithMandatorySkillsDeclaredSavesTheTournament()
    {
        var player = Player(10);
        var tournament = GivenOpenTournament();
        tournament.RequiredSkillIds = [3];
        repertoire.Setup(r => r.GetAllByPlayerId(player.Id))
            .Returns([new PlayerSkill(player, new Skill { Id = 3 }, 2, DateOnly.FromDateTime(DateTime.Today))]);

        var registration = service.Register(TournamentId, player);

        Assert.AreSame(player, registration.Player);
        Assert.AreSame(registration, tournament.Registrations.Single());
        tournaments.Verify(r => r.Update(tournament), Times.Once);
    }

    [TestMethod]
    public void RegisterInUnknownTournamentThrows()
    {
        Assert.ThrowsExactly<TournamentNotFoundException>(() => service.Register(99, Player(10)));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void SetStatusCancelledCancelsOwnRegistrationAndSavesTheTournament()
    {
        var player = Player(10);
        var tournament = GivenOpenTournament();
        tournament.Register(player, []).Id = 7;

        var registration = service.SetStatus(TournamentId, 7, RegistrationStatus.Cancelled, player);

        Assert.AreEqual(RegistrationStatus.Cancelled, registration.Status);
        tournaments.Verify(r => r.Update(tournament), Times.Once);
    }

    [TestMethod]
    [DataRow(RegistrationStatus.Accepted)]
    [DataRow(RegistrationStatus.Eliminated)]
    public void SetStatusOtherThanCancelledThrows(RegistrationStatus status)
    {
        var player = Player(10);
        var tournament = GivenOpenTournament();
        var registration = tournament.Register(player, []);
        registration.Id = 7;

        Assert.ThrowsExactly<ValidationException>(() => service.SetStatus(TournamentId, 7, status, player));
        Assert.AreEqual(RegistrationStatus.Accepted, registration.Status);
    }

    [TestMethod]
    public void SetStatusInUnknownTournamentThrows()
    {
        Assert.ThrowsExactly<TournamentNotFoundException>(
            () => service.SetStatus(99, 7, RegistrationStatus.Cancelled, Player(10)));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void GetAllAsPlayerReturnsOnlyOwnRegistrations()
    {
        var player = Player(10);
        var tournament = GivenTournamentWith(Player(10), Player(11));
        StubTournaments(tournament);

        var entries = service.GetAll(new RegistrationFilter(), player);

        var entry = entries.Single();
        Assert.AreEqual(player.Id, entry.Registration.Player.Id);
    }

    [TestMethod]
    public void GetAllAsOrganizerReturnsOnlyRegistrationsOfOwnTournaments()
    {
        var organizer = UserWithRole(7, Role.Organizer);
        var ownTournament = GivenTournamentWith(Player(10));
        ownTournament.OrganizerId = organizer.Id;
        var otherTournament = GivenTournamentWith(Player(11));
        otherTournament.OrganizerId = 8;
        StubTournaments(ownTournament, otherTournament);

        var entries = service.GetAll(new RegistrationFilter(), organizer);

        Assert.AreSame(ownTournament, entries.Single().Tournament);
    }

    [TestMethod]
    public void GetAllAsAdministratorReturnsAllRegistrations()
    {
        var admin = UserWithRole(1, Role.Administrator);
        StubTournaments(GivenTournamentWith(Player(10)), GivenTournamentWith(Player(11), Player(12)));

        var entries = service.GetAll(new RegistrationFilter(), admin);

        Assert.HasCount(3, entries.ToList());
    }

    [TestMethod]
    public void GetAllFiltersByTournamentId()
    {
        var admin = UserWithRole(1, Role.Administrator);
        var first = GivenTournamentWith(Player(10));
        var second = new Tournament { Id = 2, Capacity = 4, Status = TournamentStatus.Open };
        second.Registrations.Add(new Registration(Player(11)));
        StubTournaments(first, second);
        tournaments.Setup(r => r.GetById(2)).Returns(second);

        var entries = service.GetAll(new RegistrationFilter(TournamentId: 2), admin);

        Assert.AreSame(second, entries.Single().Tournament);
    }

    [TestMethod]
    public void GetAllFiltersByStatus()
    {
        var admin = UserWithRole(1, Role.Administrator);
        var tournament = GivenTournamentWith(Player(10), Player(11));
        tournament.Registrations[1].Cancel();
        StubTournaments(tournament);

        var entries = service.GetAll(new RegistrationFilter(Status: RegistrationStatus.Cancelled), admin);

        Assert.AreEqual(RegistrationStatus.Cancelled, entries.Single().Registration.Status);
    }

    [TestMethod]
    public void GetAllFromDateReturnsRegistrationsOnOrAfterIt()
    {
        var admin = UserWithRole(1, Role.Administrator);
        var tournament = GivenTournamentWith(Player(10), Player(11));
        tournament.Registrations[0].RegisteredAt = new DateTime(2026, 10, 1, 18, 30, 0, DateTimeKind.Utc);
        tournament.Registrations[1].RegisteredAt = new DateTime(2026, 10, 5, 18, 30, 0, DateTimeKind.Utc);
        StubTournaments(tournament);

        var entries = service.GetAll(new RegistrationFilter(From: new DateOnly(2026, 10, 3)), admin);

        Assert.AreEqual(new DateTime(2026, 10, 5, 18, 30, 0, DateTimeKind.Utc), entries.Single().Registration.RegisteredAt);
    }

    [TestMethod]
    public void GetAllToDateReturnsRegistrationsOnOrBeforeIt()
    {
        var admin = UserWithRole(1, Role.Administrator);
        var tournament = GivenTournamentWith(Player(10), Player(11));
        tournament.Registrations[0].RegisteredAt = new DateTime(2026, 10, 1, 18, 30, 0, DateTimeKind.Utc);
        tournament.Registrations[1].RegisteredAt = new DateTime(2026, 10, 5, 18, 30, 0, DateTimeKind.Utc);
        StubTournaments(tournament);

        var entries = service.GetAll(new RegistrationFilter(To: new DateOnly(2026, 10, 3)), admin);

        Assert.AreEqual(new DateTime(2026, 10, 1, 18, 30, 0, DateTimeKind.Utc), entries.Single().Registration.RegisteredAt);
    }

    [TestMethod]
    public void GetAllToDateIncludesRegistrationsMadeLaterThatDay()
    {
        var admin = UserWithRole(1, Role.Administrator);
        var tournament = GivenTournamentWith(Player(10));
        tournament.Registrations[0].RegisteredAt = new DateTime(2026, 10, 3, 23, 59, 0, DateTimeKind.Utc);
        StubTournaments(tournament);

        var entries = service.GetAll(new RegistrationFilter(To: new DateOnly(2026, 10, 3)), admin);

        Assert.HasCount(1, entries);
    }

    // En Montevideo las 22:30 del 3 se guardan como 01:30 UTC del 4: el día del filtro es el local.
    [TestMethod]
    public void GetAllToDateUsesTheLocalDayOfRegistrationsStoredInUtc()
    {
        var admin = UserWithRole(1, Role.Administrator);
        var tournament = GivenTournamentWith(Player(10));
        tournament.Registrations[0].RegisteredAt = new DateTime(2026, 10, 4, 1, 30, 0, DateTimeKind.Utc);
        StubTournaments(tournament);

        var entries = service.GetAll(new RegistrationFilter(To: new DateOnly(2026, 10, 3)), admin);

        Assert.HasCount(1, entries);
    }

    [TestMethod]
    public void GetAllCombinesScopeAndFilters()
    {
        var player = Player(10);
        var tournament = GivenTournamentWith(player, Player(11));
        tournament.Registrations[0].RegisteredAt = new DateTime(2026, 10, 5, 18, 30, 0, DateTimeKind.Utc);
        tournament.Registrations[1].RegisteredAt = new DateTime(2026, 10, 5, 18, 30, 0, DateTimeKind.Utc);
        StubTournaments(tournament);
        tournaments.Setup(r => r.GetById(tournament.Id)).Returns(tournament);

        var entries = service.GetAll(new RegistrationFilter(TournamentId: tournament.Id, Status: RegistrationStatus.Accepted, From: new DateOnly(2026, 9, 28)), player);

        var entry = entries.Single();
        Assert.AreEqual(player.Id, entry.Registration.Player.Id);
        Assert.AreSame(tournament, entry.Tournament);
    }

    [TestMethod]
    public void GetAllWithUnknownTournamentThrows()
    {
        tournaments.Setup(r => r.GetById(99)).Returns((Tournament?)null);

        Assert.ThrowsExactly<TournamentNotFoundException>(() =>
            service.GetAll(new RegistrationFilter(TournamentId: 99), UserWithRole(1, Role.Administrator)));
    }

    [TestMethod]
    public void GetAllAsOrganizerOfAnotherTournamentThrows()
    {
        var organizer = UserWithRole(7, Role.Organizer);
        var tournament = GivenTournamentWith(Player(10));
        tournament.OrganizerId = 8;
        tournaments.Setup(r => r.GetById(tournament.Id)).Returns(tournament);

        Assert.ThrowsExactly<NotTournamentOrganizerException>(() =>
            service.GetAll(new RegistrationFilter(TournamentId: tournament.Id), organizer));
    }

    [TestMethod]
    public void GetAllAsOrganizerWithOwnTournamentIdReturnsItsRegistrations()
    {
        var organizer = UserWithRole(7, Role.Organizer);
        var tournament = GivenTournamentWith(Player(10), Player(11));
        tournament.OrganizerId = organizer.Id;
        tournaments.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        StubTournaments(tournament);

        var entries = service.GetAll(new RegistrationFilter(TournamentId: tournament.Id), organizer);

        Assert.HasCount(2, entries);
    }

    [TestMethod]
    public void GetAllAsPlayerWithTournamentIdReturnsOnlyOwn()
    {
        var player = Player(10);
        var tournament = GivenTournamentWith(player, Player(11));
        tournaments.Setup(r => r.GetById(tournament.Id)).Returns(tournament);
        StubTournaments(tournament);

        var entries = service.GetAll(new RegistrationFilter(TournamentId: tournament.Id), player);

        Assert.AreEqual(player.Id, entries.Single().Registration.Player.Id);
    }

    [TestMethod]
    public void GetAllWithFromAfterToThrows()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        Assert.ThrowsExactly<ValidationException>(() =>
            service.GetAll(new RegistrationFilter(From: today, To: today.AddDays(-1)), Player(10)));
    }

    [TestMethod]
    public void GetAllWithNoMatchesReturnsEmpty()
    {
        StubTournaments(GivenTournamentWith(Player(10)));

        var entries = service.GetAll(new RegistrationFilter(Status: RegistrationStatus.Eliminated), Player(10));

        Assert.AreEqual(0, entries.Count());
    }

    private Tournament GivenTournamentWith(params User[] players)
    {
        var tournament = new Tournament { Id = ++lastTournamentId, Capacity = 8, Status = TournamentStatus.Open, OrganizerId = 2 };
        foreach (var player in players)
        {
            tournament.Registrations.Add(new Registration(player));
        }

        return tournament;
    }

    private void StubTournaments(params Tournament[] stored) =>
        tournaments.Setup(r => r.GetAll()).Returns(stored);

    private static User UserWithRole(int id, Role role) =>
        new("Ana", "Perez", $"user{id}@farmeort.uy", $"user{id}", "PepePassword#12345", new DateTime(2000, 1, 1), role)
        {
            Id = id,
        };

    private int lastTournamentId;

    private Tournament GivenOpenTournament()
    {
        var tournament = new Tournament { Id = TournamentId, Capacity = 4, Status = TournamentStatus.Open };
        tournaments.Setup(r => r.GetById(TournamentId)).Returns(tournament);

        return tournament;
    }

    private static User Player(int id) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player)
        {
            Id = id,
        };
}