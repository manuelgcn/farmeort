using FarmeORT.Domain;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class PlayerSkillRepositoryTests
{
    private static readonly DateOnly DeclarationDate = new(2026, 9, 1);

    [TestMethod]
    public void AddPersistsDetailsAndNavigationsWithoutDuplicatingDetachedPrincipals()
    {
        using var database = new RepositoryDatabase();
        var player = RepositoryDatabase.Player();
        var skill = RepositoryDatabase.Skill();
        using (var context = database.NewContext())
        {
            context.AddRange(player, skill);
            context.SaveChanges();
        }

        using (var context = database.NewContext())
        {
            var declaration = new PlayerSkill(player, skill, 4, DeclarationDate);
            Assert.AreSame(declaration, new PlayerSkillRepository(context).Add(declaration));
        }

        using var read = database.NewContext();
        var saved = new PlayerSkillRepository(read).GetByPlayerAndSkill(player.Id, skill.Id)!;
        Assert.AreEqual(4, saved.Level);
        Assert.AreEqual(DeclarationDate, saved.DeclarationDate);
        Assert.AreEqual(player.Id, saved.Player.Id);
        Assert.AreEqual(player.Nickname, saved.Player.Nickname);
        Assert.AreEqual(skill.Id, saved.Skill.Id);
        Assert.AreEqual(skill.Name, saved.Skill.Name);
        Assert.AreEqual(1, read.Users.Count());
        Assert.AreEqual(1, read.Skills.Count());
    }

    [TestMethod]
    public void LookupAndListSelectOnlyRequestedPlayerAndLoadInactiveSkills()
    {
        using var database = new RepositoryDatabase();
        var player = RepositoryDatabase.Player();
        var other = RepositoryDatabase.Player("OtherPlayer");
        var first = RepositoryDatabase.Skill();
        var second = RepositoryDatabase.Skill("AURA02");
        using (var context = database.NewContext())
        {
            context.AddRange(player, other, first, second);
            context.SaveChanges();
            var repository = new PlayerSkillRepository(context);
            repository.Add(new PlayerSkill(player, first, 2, DeclarationDate));
            repository.Add(new PlayerSkill(player, second, 5, DeclarationDate));
            repository.Add(new PlayerSkill(other, first, 1, DeclarationDate));
            first.Deactivate();
            context.SaveChanges();
        }

        using var read = database.NewContext();
        var queries = new PlayerSkillRepository(read);
        var declarations = queries.GetAllByPlayerId(player.Id).ToArray();
        Assert.HasCount(2, declarations);
        Assert.IsTrue(declarations.All(declaration => declaration.Player.Nickname == player.Nickname));
        CollectionAssert.AreEquivalent(new[] { first.Code, second.Code }, declarations.Select(declaration => declaration.Skill.Code).ToArray());
        Assert.IsFalse(queries.GetByPlayerAndSkill(player.Id, first.Id)!.Skill.IsActive);
        Assert.AreEqual(1, queries.GetByPlayerAndSkill(other.Id, first.Id)!.Level);
        Assert.IsNull(queries.GetByPlayerAndSkill(other.Id, second.Id));
        Assert.IsNull(queries.GetByPlayerAndSkill(int.MaxValue, first.Id));
        Assert.IsEmpty(queries.GetAllByPlayerId(int.MaxValue));
    }

    [TestMethod]
    public void RemovePersistsOnlySelectedDeclarationAndPreservesPrincipals()
    {
        using var database = new RepositoryDatabase();
        var player = RepositoryDatabase.Player();
        var other = RepositoryDatabase.Player("OtherPlayer");
        var skill = RepositoryDatabase.Skill();
        var second = RepositoryDatabase.Skill("AURA02");
        using (var context = database.NewContext())
        {
            context.AddRange(player, other, skill, second);
            context.SaveChanges();
            var repository = new PlayerSkillRepository(context);
            repository.Add(new PlayerSkill(player, skill, 3, DeclarationDate));
            repository.Add(new PlayerSkill(player, second, 4, DeclarationDate));
            repository.Add(new PlayerSkill(other, skill, 5, DeclarationDate));
        }

        using (var context = database.NewContext())
        {
            var repository = new PlayerSkillRepository(context);
            repository.Remove(repository.GetByPlayerAndSkill(player.Id, skill.Id)!);
        }

        using var read = database.NewContext();
        var queries = new PlayerSkillRepository(read);
        Assert.IsNull(queries.GetByPlayerAndSkill(player.Id, skill.Id));
        Assert.IsNotNull(queries.GetByPlayerAndSkill(player.Id, second.Id));
        Assert.IsNotNull(queries.GetByPlayerAndSkill(other.Id, skill.Id));
        Assert.AreEqual(2, read.Users.Count());
        Assert.AreEqual(2, read.Skills.Count());
        Assert.AreEqual(2, read.PlayerSkills.Count());
    }
}
