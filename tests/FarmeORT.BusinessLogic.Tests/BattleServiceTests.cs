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
    private const int OrganizerId = 7;
    private const string Comment = "El rival abandonó la batalla.";
    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly Mock<IPlayerSkillRepository> playerSkills = new();
    private readonly Mock<IUserRepository> users = new();
    private readonly Mock<IEloCalculator> elo = new();
    private readonly IBattleService service;

    public BattleServiceTests()
    {
        service = new BattleService(tournaments.Object, playerSkills.Object, users.Object, elo.Object);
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

    [TestMethod]
    public void ResolvingUnknownBattleThrowsNotFound()
    {
        Assert.ThrowsExactly<BattleNotFoundException>(
            () => service.Resolve(BattleId, OrganizerId, SecondPlayerId, Comment));
    }

    [TestMethod]
    public void OrganizerOfAnotherTournamentCannotResolve()
    {
        var tournament = GivenTournamentWithBattle();
        var battle = tournament.GetRounds().Single().Battles.Single();

        Assert.ThrowsExactly<NotTournamentOrganizerException>(
            () => service.Resolve(BattleId, OrganizerId + 1, SecondPlayerId, Comment));
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        tournaments.Verify(t => t.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void ResolvingAppliesTheInjectedEloCalculatorAndPersistsBothPlayersAndTheTournament()
    {
        var tournament = GivenTournamentWithBattle();
        elo.Setup(e => e.Calculate(User.InitialElo, User.InitialElo)).Returns((1216, 1184));

        var battle = service.Resolve(BattleId, OrganizerId, SecondPlayerId, Comment);

        var (first, second) = (battle.Participants[0], battle.Participants[1]);
        elo.Verify(e => e.Calculate(User.InitialElo, User.InitialElo), Times.Once);
        Assert.AreEqual(BattleStatus.Finished, battle.Status);
        Assert.AreSame(second, battle.Winner);
        Assert.AreEqual(1216, second.Registration.Player.Elo);
        Assert.AreEqual(1184, first.Registration.Player.Elo);
        Assert.AreEqual(RegistrationStatus.Eliminated, first.Registration.Status);
        users.Verify(u => u.Update(first.Registration.Player), Times.Once);
        users.Verify(u => u.Update(second.Registration.Player), Times.Once);
        tournaments.Verify(t => t.Update(tournament), Times.Once);
    }

    [TestMethod]
    public void RejectedVerdictPersistsNothing()
    {
        GivenTournamentWithBattle();

        Assert.ThrowsExactly<WinnerNotAParticipantException>(
            () => service.Resolve(BattleId, OrganizerId, 99, Comment));
        users.Verify(u => u.Update(It.IsAny<User>()), Times.Never);
        tournaments.Verify(t => t.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void ListingWithoutTournamentThrowsValidation()
    {
        Assert.ThrowsExactly<ValidationException>(() => service.GetAll(new BattleFilter(), Administrator));
    }

    [TestMethod]
    public void ListingBattlesOfUnknownTournamentThrowsNotFound()
    {
        Assert.ThrowsExactly<TournamentNotFoundException>(
            () => service.GetAll(new BattleFilter(TournamentId: 1), Administrator));
    }

    private Tournament GivenTournamentWithBattle(params int[] mandatorySkillIds)
    {
        var first = new Registration(Player(FirstPlayerId));
        var second = new Registration(Player(SecondPlayerId));
        var tournament = new Tournament { Id = 1, OrganizerId = OrganizerId, RequiredSkillIds = [.. mandatorySkillIds] };
        tournament.Registrations.AddRange([first, second]);
        tournament.AddRound([new Battle(first, second, firstPlaysFirst: true) { Id = BattleId }]);
        tournaments.Setup(t => t.GetByBattleId(BattleId)).Returns(tournament);

        return tournament;
    }

    private void GivenRepertoire(int playerId, params int[] skillIds) =>
        playerSkills.Setup(p => p.GetAllByPlayerId(playerId)).Returns(skillIds.Select(skillId =>
            new PlayerSkill(Player(playerId), new Skill { Id = skillId }, 3, DateOnly.FromDateTime(DateTime.Today))).ToList());

    private static User Player(int id) => UserFor(id, Role.Player);

    private static User Administrator => UserFor(99, Role.Administrator);

    private static User UserFor(int id, Role role) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "PepePassword#12345",
            new DateTime(2000, 1, 1), role)
        { Id = id };
}