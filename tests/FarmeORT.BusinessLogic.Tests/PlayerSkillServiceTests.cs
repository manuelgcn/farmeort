using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class PlayerSkillServiceTests
{
    private readonly Mock<ISkillRepository> skills = new(MockBehavior.Strict);
    private readonly Mock<IPlayerSkillRepository> repertoire = new(MockBehavior.Strict);
    private readonly Mock<ITournamentRepository> tournaments = new(MockBehavior.Strict);
    private readonly DateOnly date = new(2026, 9, 1);
    private readonly User player = Player(1);
    private readonly Skill skill = new()
    {
        Id = 7,
        Code = "AURA01",
        Name = "Aura farming",
        Description = "Posar con calma absoluta mientras todo explota",
        Category = SkillCategory.Gestual,
        Difficulty = 3,
    };

    private IPlayerSkillService Service => new PlayerSkillService(skills.Object, repertoire.Object, tournaments.Object);

    [TestMethod]
    public void RemoveUndeclaredSkillThrowsWithoutQueryingTournamentsOrRemoving()
    {
        repertoire.Setup(r => r.GetByPlayerAndSkill(player.Id, skill.Id)).Returns((PlayerSkill?)null);

        var exception = Assert.ThrowsExactly<PlayerSkillNotFoundException>(() => Service.Remove(player, skill.Id));

        Assert.IsInstanceOfType<NotFoundException>(exception);
        Assert.AreEqual("La skill no está declarada en el repertorio del jugador.", exception.Message);
        repertoire.Verify(r => r.GetByPlayerAndSkill(player.Id, skill.Id), Times.Once);
        repertoire.Verify(r => r.Remove(It.IsAny<PlayerSkill>()), Times.Never);
        repertoire.VerifyNoOtherCalls();
        tournaments.VerifyNoOtherCalls();
        skills.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void RemoveWithoutTournamentsRemovesExactDeclarationIncludingInactiveSkill(bool deactivate)
    {
        var declaration = new PlayerSkill(player, skill, 3, date);
        if (deactivate)
        {
            skill.Deactivate();
        }

        AssertRemovalSucceeds(declaration, []);
    }

    [TestMethod]
    [DataRow(TournamentStatus.Open)]
    [DataRow(TournamentStatus.InProgress)]
    [DataRow(TournamentStatus.Suspended)]
    public void RemoveRequiredSkillWithOwnAcceptedRegistrationInNonterminalTournamentThrows(TournamentStatus status)
    {
        var declaration = new PlayerSkill(player, skill, 3, date);
        var tournament = new Tournament { Status = status, RequiredSkillIds = [skill.Id] };
        tournament.Registrations.Add(new Registration(player));
        repertoire.Setup(r => r.GetByPlayerAndSkill(player.Id, skill.Id)).Returns(declaration);
        tournaments.Setup(r => r.GetAll()).Returns([tournament]);

        var exception = Assert.ThrowsExactly<PlayerSkillRemovalBlockedException>(() => Service.Remove(player, skill.Id));

        Assert.IsInstanceOfType<BusinessRuleException>(exception);
        Assert.AreEqual("No se puede quitar la skill: es obligatoria en un torneo no finalizado ni cancelado en el que el jugador tiene una inscripción aceptada.", exception.Message);
        repertoire.Verify(r => r.GetByPlayerAndSkill(player.Id, skill.Id), Times.Once);
        repertoire.Verify(r => r.Remove(It.IsAny<PlayerSkill>()), Times.Never);
        repertoire.VerifyNoOtherCalls();
        tournaments.Verify(r => r.GetAll(), Times.Once);
        tournaments.VerifyNoOtherCalls();
        skills.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(TournamentStatus.Finished)]
    [DataRow(TournamentStatus.Cancelled)]
    public void RemoveRequiredSkillInTerminalTournamentSucceeds(TournamentStatus status)
    {
        var tournament = new Tournament { Status = status, RequiredSkillIds = [skill.Id] };
        tournament.Registrations.Add(new Registration(player));

        AssertRemovalSucceeds(new PlayerSkill(player, skill, 3, date), [tournament]);
    }

    [TestMethod]
    [DataRow(RegistrationStatus.Eliminated)]
    [DataRow(RegistrationStatus.Cancelled)]
    public void RemoveRequiredSkillWithNonacceptedRegistrationSucceeds(RegistrationStatus status)
    {
        var tournament = new Tournament { RequiredSkillIds = [skill.Id] };
        var registration = new Registration(player);
        if (status == RegistrationStatus.Eliminated)
        {
            registration.Eliminate();
        }
        else
        {
            registration.Cancel();
        }

        tournament.Registrations.Add(registration);

        AssertRemovalSucceeds(new PlayerSkill(player, skill, 3, date), [tournament]);
    }

    [TestMethod]
    public void RemoveRequiredSkillWithAnotherPlayersAcceptedRegistrationSucceeds()
    {
        var tournament = new Tournament { RequiredSkillIds = [skill.Id] };
        tournament.Registrations.Add(new Registration(Player(2)));

        AssertRemovalSucceeds(new PlayerSkill(player, skill, 3, date), [tournament]);
    }

    [TestMethod]
    public void RemoveWhenTournamentRequiresAnotherSkillSucceeds()
    {
        var tournament = new Tournament { RequiredSkillIds = [skill.Id + 1] };
        tournament.Registrations.Add(new Registration(player));

        AssertRemovalSucceeds(new PlayerSkill(player, skill, 3, date), [tournament]);
    }

    [TestMethod]
    public void RemoveRequiredSkillWithoutRegistrationSucceeds()
    {
        var tournament = new Tournament { RequiredSkillIds = [skill.Id] };

        AssertRemovalSucceeds(new PlayerSkill(player, skill, 3, date), [tournament]);
    }

    [TestMethod]
    public void RemoveDoesNotCombineRegistrationAndRequiredSkillAcrossTournaments()
    {
        var first = new Tournament { Id = 1, RequiredSkillIds = [skill.Id + 1] };
        first.Registrations.Add(new Registration(player));
        var second = new Tournament { Id = 2, RequiredSkillIds = [skill.Id] };
        second.Registrations.Add(new Registration(Player(2)));

        AssertRemovalSucceeds(new PlayerSkill(player, skill, 3, date), [first, second]);
    }

    private void AssertRemovalSucceeds(PlayerSkill declaration, IEnumerable<Tournament> storedTournaments)
    {
        repertoire.Setup(r => r.GetByPlayerAndSkill(player.Id, skill.Id)).Returns(declaration);
        tournaments.Setup(r => r.GetAll()).Returns(storedTournaments);
        repertoire.Setup(r => r.Remove(It.Is<PlayerSkill>(value => ReferenceEquals(value, declaration))));

        Service.Remove(player, skill.Id);

        repertoire.Verify(r => r.GetByPlayerAndSkill(player.Id, skill.Id), Times.Once);
        repertoire.Verify(r => r.Remove(It.Is<PlayerSkill>(value => ReferenceEquals(value, declaration))), Times.Once);
        repertoire.VerifyNoOtherCalls();
        tournaments.Verify(r => r.GetAll(), Times.Once);
        tournaments.VerifyNoOtherCalls();
        skills.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void MissingSkillThrowsWithoutPersisting()
    {
        skills.Setup(r => r.GetById(7)).Returns((Skill?)null);

        var exception = Assert.ThrowsExactly<SkillNotFoundException>(() => Service.Add(player, 7, 3, date));

        Assert.AreEqual("No existe una skill con id 7.", exception.Message);
        repertoire.Verify(r => r.Add(It.IsAny<PlayerSkill>()), Times.Never);
        repertoire.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void InactiveSkillThrowsExplicitConflictWithoutPersisting()
    {
        skill.Deactivate();
        skills.Setup(r => r.GetById(7)).Returns(skill);

        var exception = Assert.ThrowsExactly<InactiveSkillException>(() => Service.Add(player, 7, 3, date));

        Assert.AreEqual("La skill 7 está inactiva y no puede declararse.", exception.Message);
        repertoire.Verify(r => r.Add(It.IsAny<PlayerSkill>()), Times.Never);
        repertoire.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(0, false)]
    [DataRow(6, false)]
    [DataRow(3, true)]
    public void InvalidDeclarationThrowsWithoutPersisting(int level, bool missingDate)
    {
        skills.Setup(r => r.GetById(7)).Returns(skill);

        Assert.ThrowsExactly<ValidationException>(() => Service.Add(player, 7, level, missingDate ? default : date));

        repertoire.Verify(r => r.Add(It.IsAny<PlayerSkill>()), Times.Never);
        repertoire.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void DuplicateThrowsConflictWithoutPersisting()
    {
        skills.Setup(r => r.GetById(7)).Returns(skill);
        repertoire.Setup(r => r.GetByPlayerAndSkill(1, 7)).Returns(new PlayerSkill(player, skill, 1, date));

        var exception = Assert.ThrowsExactly<PlayerSkillAlreadyDeclaredException>(() => Service.Add(player, 7, 3, date));

        Assert.IsInstanceOfType<BusinessRuleException>(exception);
        Assert.AreEqual("La skill ya está declarada en el repertorio del jugador.", exception.Message);
        repertoire.Verify(r => r.Add(It.IsAny<PlayerSkill>()), Times.Never);
    }

    [TestMethod]
    public void SuccessReturnsStoredDeclarationAndDoesNotChangeCatalog()
    {
        skills.Setup(r => r.GetById(7)).Returns(skill);
        repertoire.Setup(r => r.GetByPlayerAndSkill(1, 7)).Returns((PlayerSkill?)null);
        PlayerSkill? stored = null;
        repertoire.Setup(r => r.Add(It.IsAny<PlayerSkill>())).Returns((PlayerSkill declaration) => stored = declaration);

        var result = Service.Add(player, 7, 5, date);

        Assert.AreSame(stored, result);
        Assert.AreSame(player, result.Player);
        Assert.AreSame(skill, result.Skill);
        Assert.AreEqual(5, result.Level);
        Assert.AreEqual(date, result.DeclarationDate);
        Assert.AreEqual(7, skill.Id);
        Assert.AreEqual("AURA01", skill.Code);
        Assert.AreEqual("Aura farming", skill.Name);
        Assert.AreEqual("Posar con calma absoluta mientras todo explota", skill.Description);
        Assert.AreEqual(SkillCategory.Gestual, skill.Category);
        Assert.AreEqual(3, skill.Difficulty);
        Assert.IsTrue(skill.IsActive);
        repertoire.Verify(r => r.Add(It.IsAny<PlayerSkill>()), Times.Once);
        repertoire.Verify(r => r.GetByPlayerAndSkill(1, 7), Times.Once);
        skills.Verify(r => r.GetById(7), Times.Once);
        skills.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void DeclarationByAnotherPlayerDoesNotConflict()
    {
        var otherPlayer = Player(2);
        var existing = new PlayerSkill(otherPlayer, skill, 1, date);
        skills.Setup(r => r.GetById(7)).Returns(skill);
        repertoire.Setup(r => r.GetByPlayerAndSkill(It.IsAny<int>(), 7))
            .Returns((int playerId, int _) => playerId == 2 ? existing : null);
        repertoire.Setup(r => r.Add(It.IsAny<PlayerSkill>())).Returns((PlayerSkill declaration) => declaration);

        var result = Service.Add(player, 7, 3, date);

        Assert.AreSame(player, result.Player);
        repertoire.Verify(r => r.GetByPlayerAndSkill(1, 7), Times.Once);
        repertoire.Verify(r => r.GetByPlayerAndSkill(2, 7), Times.Never);
        repertoire.Verify(r => r.Add(It.IsAny<PlayerSkill>()), Times.Once);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void GetAllReturnsOnlyCurrentPlayersDeclarationsIncludingInactiveSkills(bool deactivate)
    {
        var own = new PlayerSkill(player, skill, 4, date);
        var other = new PlayerSkill(Player(2), skill, 1, date.AddDays(-1));
        if (deactivate)
        {
            skill.Deactivate();
        }

        repertoire.Setup(r => r.GetAllByPlayerId(It.IsAny<int>()))
            .Returns((int playerId) => new[] { own, other }.Where(declaration => declaration.Player.Id == playerId));

        var result = Service.GetAll(player).ToList();

        CollectionAssert.AreEqual(new[] { own }, result);
        Assert.AreEqual(4, result[0].Level);
        Assert.AreEqual(date, result[0].DeclarationDate);
        Assert.AreSame(skill, result[0].Skill);
        Assert.AreEqual("Aura farming", result[0].Skill.Name);
        Assert.AreEqual(!deactivate, result[0].Skill.IsActive);
        repertoire.Verify(r => r.GetAllByPlayerId(1), Times.Once);
        repertoire.VerifyNoOtherCalls();
        skills.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void GetAllForEmptyRepertoireReturnsEmptyCollection()
    {
        repertoire.Setup(r => r.GetAllByPlayerId(1)).Returns([]);

        Assert.IsEmpty(Service.GetAll(player));

        repertoire.Verify(r => r.GetAllByPlayerId(1), Times.Once);
        repertoire.VerifyNoOtherCalls();
        skills.VerifyNoOtherCalls();
    }

    private static User Player(int id) => new(
        "Juan", "Perez", "juan@example.com", "Juan123", "ValidPassword#123", new DateTime(2000, 1, 1), Role.Player)
    { Id = id };
}