using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class InMemoryPlayerSkillRepositoryTests
{
    private readonly IPlayerSkillRepository repository = new InMemoryPlayerSkillRepository();

    [TestMethod]
    public void AddStoresAndReturnsSameDeclaration()
    {
        var declaration = Declaration(1, 7);

        Assert.AreSame(declaration, repository.Add(declaration));
        Assert.AreSame(declaration, repository.GetByPlayerAndSkill(1, 7));
    }

    [TestMethod]
    public void LookupMatchesBothIdsAcrossDistinctEntityReferences()
    {
        var first = Declaration(1, 7);
        var otherPlayer = Declaration(2, 7);
        var otherSkill = Declaration(1, 8);
        repository.Add(first);
        repository.Add(otherPlayer);
        repository.Add(otherSkill);
        var equivalentPair = Declaration(1, 7);

        Assert.AreSame(first, repository.GetByPlayerAndSkill(equivalentPair.Player.Id, equivalentPair.Skill.Id));
        Assert.AreSame(otherPlayer, repository.GetByPlayerAndSkill(2, 7));
        Assert.AreSame(otherSkill, repository.GetByPlayerAndSkill(1, 8));
    }

    [TestMethod]
    [DataRow(1, 9)]
    [DataRow(2, 7)]
    public void UnknownPairReturnsNull(int playerId, int skillId)
    {
        repository.Add(Declaration(1, 7));

        Assert.IsNull(repository.GetByPlayerAndSkill(playerId, skillId));
    }

    [TestMethod]
    public void GetAllReturnsOnlyRequestedPlayersDeclarations()
    {
        var first = repository.Add(Declaration(1, 7));
        var second = repository.Add(Declaration(1, 8));
        repository.Add(Declaration(2, 7));

        CollectionAssert.AreEquivalent(new[] { first, second }, repository.GetAllByPlayerId(1).ToList());
    }

    [TestMethod]
    public void UnknownPlayerHasEmptyRepertoire()
    {
        repository.Add(Declaration(1, 7));

        Assert.IsEmpty(repository.GetAllByPlayerId(2));
    }

    [TestMethod]
    public void RemoveOnlyRemovesTargetDeclaration()
    {
        var target = repository.Add(Declaration(1, 7));
        var otherPlayer = repository.Add(Declaration(2, 7));
        var otherSkill = repository.Add(Declaration(1, 8));

        repository.Remove(target);

        Assert.IsNull(repository.GetByPlayerAndSkill(1, 7));
        Assert.AreSame(otherPlayer, repository.GetByPlayerAndSkill(2, 7));
        Assert.AreSame(otherSkill, repository.GetByPlayerAndSkill(1, 8));
    }

    private static PlayerSkill Declaration(int playerId, int skillId) => new(
        new User("Juan", "Perez", "juan@example.com", "Juan123", "ValidPassword#123",
                new DateTime(2000, 1, 1), Role.Player)
        { Id = playerId },
        new Skill { Id = skillId }, 3, new DateOnly(2026, 9, 1));
}