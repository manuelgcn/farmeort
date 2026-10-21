using FarmeORT.Domain;

using Microsoft.EntityFrameworkCore;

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

    [TestMethod]
    public void StandardRuleWithKFactorThirtyTwoIsSeeded()
    {
        using var database = new RepositoryDatabase();
        using var read = database.NewContext();

        var standard = new EloRuleRepository(read).GetById(1)!;

        Assert.AreEqual("Estándar", standard.Name);
        Assert.AreEqual(32, standard.KFactor);
    }

    [TestMethod]
    public void DuplicateNameIsRejectedByTheDatabase()
    {
        using var database = new RepositoryDatabase();
        using (var context = database.NewContext())
        {
            new EloRuleRepository(context).Add(BlitzRule());
        }

        using var write = database.NewContext();
        Assert.ThrowsExactly<DbUpdateException>(() => new EloRuleRepository(write).Add(BlitzRule()));
    }

    // "Estándar" viene sembrada por la migración: los tests usan otros nombres.
    private static EloRule BlitzRule(string name = "Blitz") => new() { Name = name, KFactor = 48 };
}
