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

    [TestMethod]
    public void PostVerdictReturnsOkWithTheFinishedBattleAndEloOfEachPlayer()
    {
        const string comment = "El rival abandonó la batalla.";
        var rival = Player(11);
        var battle = new Battle(new Registration(player), new Registration(rival), firstPlaysFirst: true) { Id = BattleId };
        battle.Resolve(rival.Id, comment, 32, (_, _, _) => (1216, 1184));
        var organizer = Player(20);
        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = organizer;
        service.Setup(s => s.Resolve(BattleId, organizer.Id, rival.Id, comment)).Returns(battle);

        var result = controller.Resolve(BattleId, new ResolveBattleRequest(rival.Id, comment));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        var verdict = (VerdictResponse)((OkObjectResult)result).Value!;
        Assert.AreEqual(BattleId, verdict.Id);
        Assert.AreEqual(BattleStatus.Finished, verdict.Status);
        Assert.AreEqual(battle.FinishedAt, verdict.FinishedAt);
        Assert.AreEqual(comment, verdict.VerdictComment);
        CollectionAssert.AreEqual(
            new[]
            {
                new VerdictParticipantResponse(player.Id, player.Nickname, false, User.InitialElo, 1184),
                new VerdictParticipantResponse(rival.Id, rival.Nickname, true, User.InitialElo, 1216),
            },
            verdict.Participants.ToArray());
    }

    [TestMethod]
    public void PostVerdictWithoutWinnerIdThrows()
    {
        Assert.ThrowsExactly<ValidationException>(
            () => controller.Resolve(BattleId, new ResolveBattleRequest(null, "El rival abandonó la batalla.")));
        service.Verify(s => s.Resolve(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>()),
            Times.Never);
    }

    [TestMethod]
    public void GetAllReturnsTheFilteredBattlesWithTheirRoundAndPlayers()
    {
        var rival = Player(11);
        var battle = new Battle(new Registration(player), new Registration(rival), firstPlaysFirst: true) { Id = BattleId };
        var filter = new BattleFilter(TournamentId: 1, BattleStatus.Pending, Round: 2, PlayerId: player.Id);
        service.Setup(s => s.GetAll(filter, player)).Returns([new BattleDetail(1, 2, battle)]);

        var result = controller.GetAll(1, BattleStatus.Pending, 2, player.Id);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        var summary = ((IEnumerable<BattleSummaryResponse>)((OkObjectResult)result).Value!).Single();
        Assert.AreEqual((BattleId, 1, 2, BattleStatus.Pending),
            (summary.Id, summary.TournamentId, summary.Round, summary.Status));
        CollectionAssert.AreEqual(
            new[]
            {
                new BattlePlayerResponse(player.Id, player.Nickname, true, false, User.InitialElo, null, null),
                new BattlePlayerResponse(rival.Id, rival.Nickname, false, false, User.InitialElo, null, null),
            },
            summary.Participants.ToArray());
    }

    [TestMethod]
    public void GetByIdReturnsTheDetailWithTurnsVerdictAndEloWonOrLost()
    {
        const string comment = "El rival abandonó la batalla.";
        var rival = Player(11);
        var skill = new Skill { Id = SkillId, Code = "AURA01", Name = "Aura farming" };
        var battle = new Battle(new Registration(player), new Registration(rival), firstPlaysFirst: true) { Id = BattleId };
        var turn = battle.Cast(player.Id, SkillId, [skill], []);
        battle.Resolve(player.Id, comment, 32, (_, _, _) => (1216, 1184));
        service.Setup(s => s.GetDetail(BattleId, player)).Returns(new BattleDetail(1, 2, battle));

        var result = controller.GetById(BattleId);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        var detail = (BattleDetailResponse)((OkObjectResult)result).Value!;
        Assert.AreEqual((BattleId, 1, 2, BattleStatus.Finished, comment, battle.FinishedAt),
            (detail.Id, detail.TournamentId, detail.Round, detail.Status, detail.VerdictComment, detail.FinishedAt));
        CollectionAssert.AreEqual(
            new[]
            {
                new BattlePlayerResponse(player.Id, player.Nickname, true, true, User.InitialElo, 1216, 16),
                new BattlePlayerResponse(rival.Id, rival.Nickname, false, false, User.InitialElo, 1184, -16),
            },
            detail.Participants.ToArray());
        var turnResponse = detail.Turns.Single();
        Assert.AreEqual((1, player.Id, player.Nickname, SkillId, "AURA01", turn.CastAt),
            (turnResponse.TurnNumber, turnResponse.PlayerId, turnResponse.Nickname, turnResponse.Skill.Id,
                turnResponse.Skill.Code, turnResponse.CastAt));
    }

    private static User Player(int id) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "PepePassword#12345",
            new DateTime(2000, 1, 1), Role.Player)
        { Id = id };
}