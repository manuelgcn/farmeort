using FarmeORT.Domain;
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
    private const int SecondPlayerId = 2;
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

    [TestMethod]
    public void CastingASkillFromTheRepertoireRegistersTheTurnAndSavesTheTournament()
    {
        var tournament = GivenTournamentWithBattle();
        GivenRepertoire(FirstPlayerId, SkillId);

        var battle = service.CastSkill(BattleId, FirstPlayerId, SkillId);

        Assert.AreEqual(SkillId, battle.Turns.Single().Skill.Id);
        tournaments.Verify(t => t.Update(tournament), Times.Once);
    }

    [TestMethod]
    public void TournamentMandatorySkillsAreForcedWithoutSavingTheRejectedCast()
    {
        var tournament = GivenTournamentWithBattle(1, 2);
        var battle = tournament.GetRounds().Single().Battles.Single();
        List<Skill> earlierSkills = [new() { Id = 3 }, new() { Id = 4 }];
        foreach (var skill in earlierSkills)
        {
            battle.Cast(FirstPlayerId, skill.Id, earlierSkills, []);
            battle.Cast(SecondPlayerId, skill.Id, earlierSkills, []);
        }
        GivenRepertoire(FirstPlayerId, 1, 2, 5);

        Assert.ThrowsExactly<MandatorySkillRequiredException>(() => service.CastSkill(BattleId, FirstPlayerId, 5));
        tournaments.Verify(t => t.Update(It.IsAny<Tournament>()), Times.Never);
    }

    private Tournament GivenTournamentWithBattle(params int[] mandatorySkillIds)
    {
        var first = new Registration(Player(FirstPlayerId));
        var second = new Registration(Player(SecondPlayerId));
        var tournament = new Tournament { Id = 1, RequiredSkillIds = [.. mandatorySkillIds] };
        tournament.Registrations.AddRange([first, second]);
        tournament.AddRound([new Battle(first, second, firstPlaysFirst: true) { Id = BattleId }]);
        tournaments.Setup(t => t.GetByBattleId(BattleId)).Returns(tournament);

        return tournament;
    }

    private void GivenRepertoire(int playerId, params int[] skillIds) =>
        playerSkills.Setup(p => p.GetAllByPlayerId(playerId)).Returns(skillIds.Select(skillId =>
            new PlayerSkill(Player(playerId), new Skill { Id = skillId }, 3, DateOnly.FromDateTime(DateTime.Today))).ToList());

    private static User Player(int id) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "PepePassword#12345",
            new DateTime(2000, 1, 1), Role.Player)
        { Id = id };
}