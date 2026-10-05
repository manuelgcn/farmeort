using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class TournamentFinalizationTests
{
    private const int TournamentId = 1;
    private const int OrganizerId = 10;
    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly IRoundService service;

    public TournamentFinalizationTests()
    {
        service = new RoundService(tournaments.Object, Mock.Of<IPairingStrategy>(), Mock.Of<IBattleFactory>());
    }

    [TestMethod]
    public void UnknownTournamentCannotBeFinished()
    {
        Assert.ThrowsExactly<TournamentNotFoundException>(() => service.Finish(TournamentId, OrganizerId));

        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }
}
