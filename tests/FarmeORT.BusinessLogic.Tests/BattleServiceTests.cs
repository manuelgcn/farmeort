using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class BattleServiceTests
{
    private const int TournamentId = 1;
    private const int BattleId = 5;
    private const int FirstPlayerId = 1;
    private const int SecondPlayerId = 2;
    private const int SkillId = 10;
    private const int OrganizerId = 7;
    private const string Comment = "El rival abandonó la batalla.";
    private const string SuspensionReason = "Falla técnica en el servidor";
    private readonly Mock<ITournamentRepository> tournaments = new();
    private readonly Mock<IPlayerSkillRepository> playerSkills = new();
    private readonly Mock<IEloCalculator> elo = new();
    private readonly IBattleService service;

    public BattleServiceTests()
    {
        service = new BattleService(tournaments.Object, playerSkills.Object, elo.Object);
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
    public void CastingInSuspendedTournamentThrowsConflictWithoutRegisteringTheTurn()
    {
        var tournament = GivenTournamentWithBattle();
        tournament.Status = TournamentStatus.InProgress;
        tournament.Suspend(SuspensionReason);
        GivenRepertoire(FirstPlayerId, SkillId);

        var error = Assert.ThrowsExactly<TournamentSuspendedException>(
            () => service.CastSkill(BattleId, FirstPlayerId, SkillId));

        StringAssert.Contains(error.Message, SuspensionReason);
        Assert.IsEmpty(tournament.GetRounds().Single().Battles.Single().Turns);
        tournaments.Verify(t => t.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void OutsiderCastingInSuspendedTournamentStillThrowsNotBattleParticipant()
    {
        var tournament = GivenTournamentWithBattle();
        tournament.Status = TournamentStatus.InProgress;
        tournament.Suspend(SuspensionReason);

        Assert.ThrowsExactly<NotBattleParticipantException>(
            () => service.CastSkill(BattleId, 99, SkillId));

        Assert.IsEmpty(tournament.GetRounds().Single().Battles.Single().Turns);
        tournaments.Verify(t => t.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void PlayerOutOfTurnCastingInSuspendedTournamentStillThrowsNotYourTurn()
    {
        var tournament = GivenTournamentWithBattle();
        tournament.Status = TournamentStatus.InProgress;
        tournament.Suspend(SuspensionReason);

        Assert.ThrowsExactly<NotYourTurnException>(
            () => service.CastSkill(BattleId, SecondPlayerId, SkillId));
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
    public void ForeignOrganizerCannotResolveSuspendedTournament()
    {
        var tournament = GivenTournamentWithBattle();
        tournament.Status = TournamentStatus.InProgress;
        tournament.Suspend(SuspensionReason);

        Assert.ThrowsExactly<NotTournamentOrganizerException>(
            () => service.Resolve(BattleId, OrganizerId + 1, SecondPlayerId, Comment));
    }

    [TestMethod]
    public void ResolvingInSuspendedTournamentThrowsConflictWithoutApplyingElo()
    {
        var tournament = GivenTournamentWithBattle();
        tournament.Status = TournamentStatus.InProgress;
        tournament.Suspend(SuspensionReason);
        var battle = tournament.GetRounds().Single().Battles.Single();

        var error = Assert.ThrowsExactly<TournamentSuspendedException>(
            () => service.Resolve(BattleId, OrganizerId, SecondPlayerId, Comment));

        StringAssert.Contains(error.Message, SuspensionReason);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.AreEqual(User.InitialElo, battle.Participants[0].Registration.Player.Elo);
        Assert.AreEqual(User.InitialElo, battle.Participants[1].Registration.Player.Elo);
        Assert.AreEqual(RegistrationStatus.Accepted, battle.Participants[0].Registration.Status);
        elo.Verify(e => e.Calculate(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        tournaments.Verify(t => t.Update(It.IsAny<Tournament>()), Times.Never);
    }

    [TestMethod]
    public void ResolvingAppliesTheInjectedEloCalculatorAndPersistsBothPlayersAndTheTournament()
    {
        var tournament = GivenTournamentWithBattle();
        elo.Setup(e => e.Calculate(User.InitialElo, User.InitialElo, 32)).Returns((1216, 1184));

        var battle = service.Resolve(BattleId, OrganizerId, SecondPlayerId, Comment);

        var (first, second) = (battle.Participants[0], battle.Participants[1]);
        elo.Verify(e => e.Calculate(User.InitialElo, User.InitialElo, 32), Times.Once);
        Assert.AreEqual(BattleStatus.Finished, battle.Status);
        Assert.AreSame(second, battle.Winner);
        Assert.AreEqual(1216, second.Registration.Player.Elo);
        Assert.AreEqual(1184, first.Registration.Player.Elo);
        Assert.AreEqual(RegistrationStatus.Eliminated, first.Registration.Status);
        tournaments.Verify(t => t.Update(tournament), Times.Once);
    }

    [TestMethod]
    public void RejectedVerdictPersistsNothing()
    {
        GivenTournamentWithBattle();

        Assert.ThrowsExactly<WinnerNotAParticipantException>(
            () => service.Resolve(BattleId, OrganizerId, 99, Comment));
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
            () => service.GetAll(new BattleFilter(TournamentId), Administrator));
    }

    [TestMethod]
    public void AdministratorListsEveryBattleOfTheTournamentWithItsRound()
    {
        GivenTournamentWithTwoRounds();

        var battles = service.GetAll(new BattleFilter(TournamentId), Administrator);

        CollectionAssert.AreEqual(new[] { (1, 1), (2, 1), (3, 2) }, IdsAndRounds(battles));
        Assert.IsTrue(battles.All(battle => battle.TournamentId == TournamentId));
    }

    [TestMethod]
    public void ListingFiltersByStatus()
    {
        GivenTournamentWithTwoRounds();

        var battles = service.GetAll(new BattleFilter(TournamentId, Status: BattleStatus.Finished), Administrator);

        CollectionAssert.AreEqual(new[] { (1, 1) }, IdsAndRounds(battles));
    }

    [TestMethod]
    public void ListingFiltersByRound()
    {
        GivenTournamentWithTwoRounds();

        var battles = service.GetAll(new BattleFilter(TournamentId, Round: 2), Administrator);

        CollectionAssert.AreEqual(new[] { (3, 2) }, IdsAndRounds(battles));
    }

    [TestMethod]
    public void ListingFiltersByPlayer()
    {
        GivenTournamentWithTwoRounds();

        var battles = service.GetAll(new BattleFilter(TournamentId, PlayerId: FirstPlayerId), Administrator);

        CollectionAssert.AreEqual(new[] { (1, 1), (3, 2) }, IdsAndRounds(battles));
    }

    [TestMethod]
    public void PlayerListsEveryBattleOfATournamentWhereTheyParticipate()
    {
        GivenTournamentWithTwoRounds();

        var battles = service.GetAll(new BattleFilter(TournamentId), Player(3));

        CollectionAssert.AreEqual(new[] { (1, 1), (2, 1), (3, 2) }, IdsAndRounds(battles));
    }

    [TestMethod]
    public void PlayerCannotListTheBattlesOfATournamentWhereTheyDoNotParticipate()
    {
        GivenTournamentWithTwoRounds();

        Assert.ThrowsExactly<NotBattleParticipantException>(
            () => service.GetAll(new BattleFilter(TournamentId), Player(5)));
    }

    [TestMethod]
    public void PlayerWhoWithdrewBeforeTheStartCannotListItsBattles()
    {
        GivenWithdrawnPlayer(GivenTournamentWithTwoRounds(), 5);

        Assert.ThrowsExactly<NotBattleParticipantException>(
            () => service.GetAll(new BattleFilter(TournamentId), Player(5)));
    }

    [TestMethod]
    public void PlayerWhoPlayedKeepsSeeingTheBattlesAfterTheTournamentIsCancelled()
    {
        var tournament = GivenTournamentWithTwoRounds();
        tournament.Cancel();

        var battles = service.GetAll(new BattleFilter(TournamentId), Player(3));

        Assert.HasCount(3, battles);
    }

    [TestMethod]
    public void AcceptedPlayerListsNoBattlesBeforeTheFirstRound()
    {
        var tournament = new Tournament { EloRuleId = 1, EloRule = new EloRule { Id = 1, Name = "Estándar", KFactor = 32 }, Id = TournamentId, OrganizerId = OrganizerId };
        tournament.Registrations.Add(new Registration(Player(5)));
        tournaments.Setup(t => t.GetById(TournamentId)).Returns(tournament);

        var battles = service.GetAll(new BattleFilter(TournamentId), Player(5));

        Assert.IsEmpty(battles);
    }

    [TestMethod]
    public void OrganizerOfAnotherTournamentCannotListItsBattles()
    {
        GivenTournamentWithTwoRounds();

        Assert.ThrowsExactly<NotTournamentOrganizerException>(
            () => service.GetAll(new BattleFilter(TournamentId), UserFor(OrganizerId + 1, Role.Organizer)));
    }

    [TestMethod]
    public void OrganizerListsEveryBattleOfTheirTournament()
    {
        GivenTournamentWithTwoRounds();

        var battles = service.GetAll(new BattleFilter(TournamentId), UserFor(OrganizerId, Role.Organizer));

        CollectionAssert.AreEqual(new[] { (1, 1), (2, 1), (3, 2) }, IdsAndRounds(battles));
    }

    [TestMethod]
    public void DetailIncludesTheBattleWithItsTournamentAndRound()
    {
        var tournament = GivenTournamentWithTwoRounds();

        var detail = service.GetDetail(3, Administrator);

        Assert.AreEqual(new BattleDetail(TournamentId, 2, tournament.GetRounds()[1].Battles.Single()), detail);
    }

    [TestMethod]
    public void PlayerSeesTheDetailOfABattleOfTheirTournamentWhereTheyDoNotPlay()
    {
        GivenTournamentWithTwoRounds();

        var detail = service.GetDetail(1, Player(3));

        Assert.AreEqual(1, detail.Battle.Id);
    }

    [TestMethod]
    public void PlayerCannotSeeTheDetailOfABattleOfATournamentWhereTheyDoNotParticipate()
    {
        GivenTournamentWithTwoRounds();

        Assert.ThrowsExactly<NotBattleParticipantException>(() => service.GetDetail(1, Player(5)));
    }

    [TestMethod]
    public void PlayerWhoWithdrewBeforeTheStartCannotSeeTheDetailOfItsBattles()
    {
        GivenWithdrawnPlayer(GivenTournamentWithTwoRounds(), 5);

        Assert.ThrowsExactly<NotBattleParticipantException>(() => service.GetDetail(1, Player(5)));
    }

    [TestMethod]
    public void OrganizerOfAnotherTournamentCannotSeeTheDetailOfItsBattles()
    {
        GivenTournamentWithTwoRounds();

        Assert.ThrowsExactly<NotTournamentOrganizerException>(
            () => service.GetDetail(1, UserFor(OrganizerId + 1, Role.Organizer)));
    }

    [TestMethod]
    public void DetailOfUnknownBattleThrowsNotFound()
    {
        Assert.ThrowsExactly<BattleNotFoundException>(() => service.GetDetail(BattleId, Administrator));
    }

    [TestMethod]
    public void PlayerSeesTheDetailOfTheirBattle()
    {
        GivenTournamentWithTwoRounds();

        var detail = service.GetDetail(2, Player(3));

        Assert.AreEqual(2, detail.Battle.Id);
    }

    private Tournament GivenTournamentWithBattle(params int[] mandatorySkillIds)
    {
        var first = new Registration(Player(FirstPlayerId));
        var second = new Registration(Player(SecondPlayerId));
        var tournament = new Tournament { EloRuleId = 1, EloRule = new EloRule { Id = 1, Name = "Estándar", KFactor = 32 }, Id = 1, OrganizerId = OrganizerId, RequiredSkillIds = [.. mandatorySkillIds] };
        tournament.Registrations.AddRange([first, second]);
        tournament.AddRound([new Battle(first, second, firstPlaysFirst: true) { Id = BattleId }]);
        tournaments.Setup(t => t.GetByBattleId(BattleId)).Returns(tournament);

        return tournament;
    }

    // Ronda 1: 1 vs 2 (Finished, ganó 1) y 3 vs 4 (Pending). Ronda 2: 1 vs 3 (Pending).
    private Tournament GivenTournamentWithTwoRounds()
    {
        var registrations = Enumerable.Range(FirstPlayerId, 4).Select(id => new Registration(Player(id))).ToList();
        var tournament = new Tournament { EloRuleId = 1, EloRule = new EloRule { Id = 1, Name = "Estándar", KFactor = 32 }, Id = TournamentId, OrganizerId = OrganizerId };
        tournament.Registrations.AddRange(registrations);
        var finished = new Battle(registrations[0], registrations[1], firstPlaysFirst: true) { Id = 1 };
        finished.Resolve(FirstPlayerId, Comment, 32, (winnerElo, loserElo, _) => (winnerElo, loserElo));
        tournament.AddRound([finished, new Battle(registrations[2], registrations[3], firstPlaysFirst: true) { Id = 2 }]);
        tournament.AddRound([new Battle(registrations[0], registrations[2], firstPlaysFirst: true) { Id = 3 }]);
        tournaments.Setup(t => t.GetById(TournamentId)).Returns(tournament);
        tournaments.Setup(t => t.GetByBattleId(It.IsInRange(1, 3, Moq.Range.Inclusive))).Returns(tournament);

        return tournament;
    }

    private static void GivenWithdrawnPlayer(Tournament tournament, int playerId)
    {
        var withdrawn = new Registration(Player(playerId));
        withdrawn.Cancel();
        tournament.Registrations.Add(withdrawn);
    }

    private static (int Id, int Round)[] IdsAndRounds(IEnumerable<BattleDetail> battles) =>
        battles.Select(battle => (battle.Battle.Id, battle.Round)).ToArray();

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