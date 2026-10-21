using FarmeORT.Domain;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class EloRuleRepositoryTests
{
    [TestMethod]
    public void AddedRuleIsReadBackFromAnotherContext()
    {
        using var database = new RepositoryDatabase();
        var rule = BlitzRule();
        using (var context = database.NewContext())
        {
            Assert.AreSame(rule, new EloRuleRepository(context).Add(rule));
        }

        using var read = database.NewContext();
        var saved = new EloRuleRepository(read).GetById(rule.Id)!;
        Assert.AreNotEqual(0, rule.Id);
        Assert.AreEqual("Blitz", saved.Name);
        Assert.AreEqual(48, saved.KFactor);
        Assert.IsNull(new EloRuleRepository(read).GetById(int.MaxValue));
    }

    // "Estándar" viene sembrada por la migración: los tests usan otros nombres.
    private static EloRule BlitzRule(string name = "Blitz") => new() { Name = name, KFactor = 48 };
}
