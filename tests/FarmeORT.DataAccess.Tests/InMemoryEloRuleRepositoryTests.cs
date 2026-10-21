using FarmeORT.Domain;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class InMemoryEloRuleRepositoryTests
{
    private readonly InMemoryEloRuleRepository repository = new();

    [TestMethod]
    public void AddAssignsConsecutiveIds()
    {
        var firstRule = repository.Add(StandardRule());
        var secondRule = repository.Add(BlitzRule());

        Assert.AreEqual(1, firstRule.Id);
        Assert.AreEqual(2, secondRule.Id);
    }

    [TestMethod]
    public void GetByIdReturnsAddedRule()
    {
        var addedRule = repository.Add(StandardRule());

        Assert.AreSame(addedRule, repository.GetById(addedRule.Id));
        Assert.IsNull(repository.GetById(int.MaxValue));
    }

    [TestMethod]
    public void GetAllReturnsEveryAddedRule()
    {
        var standard = repository.Add(StandardRule());
        var blitz = repository.Add(BlitzRule());

        CollectionAssert.AreEqual(new[] { standard, blitz }, repository.GetAll().ToList());
    }

    [TestMethod]
    public void UpdatedRuleIsVisibleOnNextRead()
    {
        var addedRule = repository.Add(StandardRule());
        addedRule.KFactor = 16;

        repository.Update(addedRule);

        Assert.AreEqual(16, repository.GetById(addedRule.Id)!.KFactor);
    }

    [TestMethod]
    public void ExistsByNameIgnoresCaseAndExcludedRule()
    {
        var addedRule = repository.Add(StandardRule());

        Assert.IsTrue(repository.ExistsByName("ESTÁNDAR"));
        Assert.IsFalse(repository.ExistsByName("Estándar", excludeRuleId: addedRule.Id));
        Assert.IsFalse(repository.ExistsByName("Blitz"));
    }

    private static EloRule StandardRule() => new() { Name = "Estándar", KFactor = 32 };

    private static EloRule BlitzRule() => new() { Name = "Blitz", KFactor = 48 };
}
