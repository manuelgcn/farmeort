using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class RoundServiceTests
{
    private const int TournamentId = 1;
    private const int OrganizerId = 10;
    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly Mock<IPairingStrategy> pairing = new();
    private readonly Mock<IBattleFactory> factory = new();
    private readonly IRoundService service;

    public RoundServiceTests()
    {
        service = new RoundService(tournaments.Object, pairing.Object, factory.Object);
    }

    [TestMethod]
    public void UnknownTournamentThrowsWithoutUpdating()
    {
        Assert.ThrowsExactly<TournamentNotFoundException>(() => service.Generate(TournamentId, OrganizerId));
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }
}
