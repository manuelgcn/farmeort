using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Battles;
using FarmeORT.WebApi.Controllers;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class BattlesControllerTests
{
    private const int BattleId = 5;
    private const int SkillId = 3;
    private readonly Mock<IBattleService> service = new();
    private readonly BattlesController controller;
    private readonly User player = Player(10);

    public BattlesControllerTests()
    {
        controller = new BattlesController(service.Object);
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = player;
    }

    [TestMethod]
    public void PostTurnReturnsCreatedTurnWithBattleStatusAndNextPlayer()
    {
        var battle = new Battle(new Registration(player), new Registration(Player(11)), firstPlaysFirst: true);
        battle.Cast(player.Id, SkillId, [new Skill { Id = SkillId }], []);
        service.Setup(s => s.CastSkill(BattleId, player.Id, SkillId)).Returns(battle);

        var result = controller.CastSkill(BattleId, new CastSkillRequest(SkillId));

        Assert.IsInstanceOfType<ObjectResult>(result);
        var createdResult = (ObjectResult)result;
        Assert.AreEqual(StatusCodes.Status201Created, createdResult.StatusCode);
        Assert.AreEqual(new TurnResponse(1, player.Id, SkillId, BattleStatus.Pending, 11), createdResult.Value);
    }

    [TestMethod]
    public void EighthTurnReturnsBattleInArbitrationWithoutNextPlayer()
    {
        var rival = Player(11);
        var battle = new Battle(new Registration(player), new Registration(rival), firstPlaysFirst: true);
        List<Skill> repertoire = [new() { Id = 1 }, new() { Id = 2 }, new() { Id = 3 }, new() { Id = 4 }];
        foreach (var skill in repertoire)
        {
            battle.Cast(player.Id, skill.Id, repertoire, []);
            battle.Cast(rival.Id, skill.Id, repertoire, []);
        }
        service.Setup(s => s.CastSkill(BattleId, player.Id, 4)).Returns(battle);

        var result = (ObjectResult)controller.CastSkill(BattleId, new CastSkillRequest(4));

        Assert.AreEqual(new TurnResponse(8, rival.Id, 4, BattleStatus.InArbitration, null), result.Value);
    }

    [TestMethod]
    public void PostTurnWithoutSkillIdThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => controller.CastSkill(BattleId, new CastSkillRequest(null)));
        service.Verify(s => s.CastSkill(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    private static User Player(int id) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "PepePassword#12345",
            new DateTime(2000, 1, 1), Role.Player)
        { Id = id };
}