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
    public void NoAcceptedRegistrationPreventsFinalization()
    {
        var tournament = GivenTournament();
        var eliminated = RegistrationFor(1);
        eliminated.Eliminate();
        var cancelled = RegistrationFor(2);
        cancelled.Cancel();
        tournament.Registrations.AddRange([eliminated, cancelled]);

        Assert.Throws<BusinessRuleException>(() => service.Finish(TournamentId, OrganizerId));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }


    [TestMethod]
    public void MultipleAcceptedRegistrationsRequireMoreRounds()
    {
        var tournament = GivenTournament();
        tournament.Registrations.AddRange([RegistrationFor(1), RegistrationFor(2)]);

        var exception = Assert.Throws<BusinessRuleException>(() => service.Finish(TournamentId, OrganizerId));

        StringAssert.Contains(exception.Message, "rondas");
        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }


    [TestMethod]
    public void InArbitrationBattlePreventsFinalization()
    {
        var tournament = GivenTournament();
        var first = RegistrationFor(1);
        var second = RegistrationFor(2);
        second.Eliminate();
        tournament.Registrations.AddRange([first, second]);
        tournament.AddRound([BattleWithStatus(first, second, BattleStatus.InArbitration)]);

        Assert.ThrowsExactly<TournamentHasUnresolvedBattlesException>(() => service.Finish(TournamentId, OrganizerId));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }


    [TestMethod]
    public void PendingBattleInEarlierRoundPreventsFinalization()
    {
        var tournament = GivenTournament();
        var first = RegistrationFor(1);
        var second = RegistrationFor(2);
        second.Eliminate();
        tournament.Registrations.AddRange([first, second]);
        tournament.AddRound([new Battle(first, second, true)]);
        tournament.AddRound([BattleWithStatus(first, second, BattleStatus.Finished)]);

        Assert.ThrowsExactly<TournamentHasUnresolvedBattlesException>(() => service.Finish(TournamentId, OrganizerId));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }

    private static Registration RegistrationFor(int playerId) =>
        new(new User("Pedro", "Perez", $"player{playerId}@farmeort.uy", $"player{playerId}",
            "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player) { Id = playerId });

    private static Battle BattleWithStatus(Registration first, Registration second, BattleStatus status)
    {
        var battle = new Battle(first, second, true);
        // Solo prepara estados existentes; su transición pertenece a las historias de batallas.
        typeof(Battle).GetProperty(nameof(Battle.Status))!.SetValue(battle, status);
        return battle;
    }


    [TestMethod]
    public void OpenTournamentCannotBeFinished()
    {
        var tournament = GivenTournament();
        tournament.Status = TournamentStatus.Open;

        Assert.ThrowsExactly<TournamentNotInProgressException>(() => service.Finish(TournamentId, OrganizerId));

        AssertUnchanged(tournament, TournamentStatus.Open);
    }


    [TestMethod]
    public void ForeignOrganizerCannotFinishTournament()
    {
        var tournament = GivenTournament();

        Assert.ThrowsExactly<NotTournamentOrganizerException>(() => service.Finish(TournamentId, 99));

        AssertUnchanged(tournament, TournamentStatus.InProgress);
    }

    private Tournament GivenTournament()
    {
        var tournament = new Tournament
        {
            Id = TournamentId,
            OrganizerId = OrganizerId,
            Status = TournamentStatus.InProgress,
            ChampionId = 77,
        };
        tournaments.Setup(r => r.GetById(TournamentId)).Returns(tournament);
        return tournament;
    }

    private void AssertUnchanged(Tournament tournament, TournamentStatus status)
    {
        Assert.AreEqual(status, tournament.Status);
        Assert.AreEqual(77, tournament.ChampionId);
        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }


    [TestMethod]
    public void UnknownTournamentCannotBeFinished()
    {
        Assert.ThrowsExactly<TournamentNotFoundException>(() => service.Finish(TournamentId, OrganizerId));

        tournaments.Verify(r => r.Update(It.IsAny<Tournament>()), Times.Never);
    }
}
