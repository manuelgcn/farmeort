using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class TournamentServiceTests
{
    private const int OrganizerId = 7;

    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly Mock<IUserRepository> users = new();
    private readonly TournamentService service;

    public TournamentServiceTests()
    {
        service = new TournamentService(tournaments.Object, users.Object);
    }

    [TestMethod]
    public void CreateAddsTournamentToRepository()
    {
        var tournament = SpringTournament();
        tournaments.Setup(r => r.Add(tournament)).Returns(tournament);

        var createdTournament = service.Create(tournament);

        Assert.AreSame(tournament, createdTournament);
        tournaments.Verify(r => r.Add(tournament), Times.Once);
    }

    [TestMethod]
    public void CreateWithDuplicateCodeThrows()
    {
        tournaments.Setup(r => r.ExistsByCode("AURA2026", null)).Returns(true);

        Assert.ThrowsExactly<TournamentCodeAlreadyExistsException>(() => service.Create(SpringTournament()));
        tournaments.Verify(r => r.Add(It.IsAny<Tournament>()), Times.Never);
    }

    private static Tournament SpringTournament()
    {
        var tournament = new Tournament
        {
            Code = "AURA2026",
            Name = "Torneo de primavera",
            Description = "Torneo abierto a todos los jugadores",
            Capacity = 8,
            OrganizerId = OrganizerId,
        };
        var startDate = DateOnly.FromDateTime(DateTime.Today).AddDays(7);
        tournament.SetDates(startDate, startDate.AddDays(2));

        return tournament;
    }
}