using FarmeORT.Exceptions;

namespace FarmeORT.Domain.Tests;

[TestClass]
public sealed class PlayerSkillTests
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void TodayAndPastDeclarationDatesAreAccepted(int days)
    {
        var date = DateOnly.FromDateTime(DateTime.Today).AddDays(days);

        Assert.AreEqual(date, new PlayerSkill(Player(), new Skill(), 3, date).DeclarationDate);
    }

    [TestMethod]
    public void TomorrowDeclarationDateThrows()
    {
        var exception = Assert.ThrowsExactly<ValidationException>(() =>
            new PlayerSkill(Player(), new Skill(), 3, DateOnly.FromDateTime(DateTime.Today).AddDays(1)));

        Assert.AreEqual("La fecha de declaración no puede ser posterior a hoy.", exception.Message);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(5)]
    public void ValidDeclarationPreservesLevelDateAndExactAssociations(int level)
    {
        var player = Player();
        var skill = new Skill { Id = 7 };
        var date = new DateOnly(2026, 9, 1);

        var declaration = new PlayerSkill(player, skill, level, date);

        Assert.AreEqual(level, declaration.Level);
        Assert.AreEqual(date, declaration.DeclarationDate);
        Assert.AreSame(player, declaration.Player);
        Assert.AreSame(skill, declaration.Skill);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(6)]
    public void InvalidLevelThrows(int level) =>
        Assert.ThrowsExactly<ValidationException>(() => new PlayerSkill(Player(), new Skill(), level, DateOnly.FromDateTime(DateTime.Today)));

    [TestMethod]
    public void DefaultDeclarationDateThrows() =>
        Assert.ThrowsExactly<ValidationException>(() => new PlayerSkill(Player(), new Skill(), 1, default));

    [TestMethod]
    public void MissingPlayerThrows() =>
        Assert.ThrowsExactly<ValidationException>(() => new PlayerSkill(null!, new Skill(), 1, DateOnly.FromDateTime(DateTime.Today)));

    [TestMethod]
    public void MissingSkillThrows() =>
        Assert.ThrowsExactly<ValidationException>(() => new PlayerSkill(Player(), null!, 1, DateOnly.FromDateTime(DateTime.Today)));

    [TestMethod]
    [DataRow(Role.Organizer)]
    [DataRow(Role.Administrator)]
    public void NonPlayerOwnerThrows(Role role) =>
        Assert.ThrowsExactly<ValidationException>(() => new PlayerSkill(Player(role), new Skill(), 1, DateOnly.FromDateTime(DateTime.Today)));

    [TestMethod]
    public void InactiveSkillThrowsExplicitBusinessRule()
    {
        var skill = new Skill { Id = 7 };
        skill.Deactivate();

        var exception = Assert.ThrowsExactly<InactiveSkillException>(() => new PlayerSkill(Player(), skill, 1, DateOnly.FromDateTime(DateTime.Today)));

        Assert.IsInstanceOfType<BusinessRuleException>(exception);
        Assert.AreEqual("La skill 7 está inactiva y no puede declararse.", exception.Message);
    }

    [TestMethod]
    public void LaterDeactivationPreservesExistingDeclaration()
    {
        var skill = new Skill();
        var declaration = new PlayerSkill(Player(), skill, 3, DateOnly.FromDateTime(DateTime.Today));

        skill.Deactivate();

        Assert.AreSame(skill, declaration.Skill);
        Assert.AreEqual(3, declaration.Level);
        Assert.IsFalse(declaration.Skill.IsActive);
    }

    private static User Player(Role role = Role.Player) => new(
        "Juan", "Perez", "juan@example.com", "Juan123", "ValidPassword#123", new DateTime(2000, 1, 1), role);
}