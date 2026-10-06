using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class BattleServiceTests
{
    private const int BattleId = 5;
    private const int FirstPlayerId = 1;
    private const int SkillId = 10;
    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly Mock<IPlayerSkillRepository> playerSkills = new();
    private readonly IBattleService service;

    public BattleServiceTests()
    {
        service = new BattleService(tournaments.Object, playerSkills.Object);
    }

    [TestMethod]
    public void CastingInUnknownBattleThrowsNotFound()
    {
        Assert.ThrowsExactly<BattleNotFoundException>(() => service.CastSkill(BattleId, FirstPlayerId, SkillId));
    }
}
