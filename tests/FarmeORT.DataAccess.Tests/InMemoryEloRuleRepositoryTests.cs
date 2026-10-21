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

    private static EloRule StandardRule() => new() { Name = "Estándar", KFactor = 32 };

    private static EloRule BlitzRule() => new() { Name = "Blitz", KFactor = 48 };
}
