using FarmeORT.Domain;
using FarmeORT.Exceptions;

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

    // Simula dos altas simultáneas que pasaron el chequeo del servicio: el índice único rechaza la segunda.
    [TestMethod]
    public void AddOfNameSavedConcurrentlyThrowsNameAlreadyExists()
    {
        using var database = new RepositoryDatabase();
        using (var context = database.NewContext())
        {
            new EloRuleRepository(context).Add(BlitzRule());
        }

        using var write = database.NewContext();
        Assert.ThrowsExactly<EloRuleNameAlreadyExistsException>(() => new EloRuleRepository(write).Add(BlitzRule()));
    }

    [TestMethod]
    public void UpdateToNameSavedConcurrentlyThrowsNameAlreadyExists()
    {
        using var database = new RepositoryDatabase();
        var rule = BlitzRule("Rapida");
        using (var context = database.NewContext())
        {
            new EloRuleRepository(context).Add(BlitzRule());
            new EloRuleRepository(context).Add(rule);
        }

        rule.Name = "Blitz";
        using var write = database.NewContext();
        Assert.ThrowsExactly<EloRuleNameAlreadyExistsException>(() => new EloRuleRepository(write).Update(rule));
    }

    [TestMethod]
    public void GetAllReturnsSeededAndAddedRules()
    {
        using var database = new RepositoryDatabase();
        using (var context = database.NewContext())
        {
            new EloRuleRepository(context).Add(BlitzRule());
        }

        using var read = database.NewContext();
        var names = new EloRuleRepository(read).GetAll().Select(rule => rule.Name).ToArray();
        CollectionAssert.AreEquivalent(new[] { "Estándar", "Blitz" }, names);
    }

    [TestMethod]
    public void UpdatePersistsChangesOfDetachedRule()
    {
        using var database = new RepositoryDatabase();
        var rule = BlitzRule();
        using (var context = database.NewContext())
        {
            new EloRuleRepository(context).Add(rule);
        }

        rule.Name = "Relámpago";
        rule.KFactor = 0;
        using (var context = database.NewContext())
        {
            new EloRuleRepository(context).Update(rule);
        }

        using var read = database.NewContext();
        var saved = new EloRuleRepository(read).GetById(rule.Id)!;
        Assert.AreEqual("Relámpago", saved.Name);
        Assert.AreEqual(0, saved.KFactor);
    }

    [TestMethod]
    public void ExistsByNameIgnoresCaseAndExcludedRule()
    {
        using var database = new RepositoryDatabase();
        var rule = BlitzRule();
        using (var context = database.NewContext())
        {
            new EloRuleRepository(context).Add(rule);
        }

        using var read = database.NewContext();
        var repository = new EloRuleRepository(read);
        Assert.IsTrue(repository.ExistsByName("BLITZ"));
        Assert.IsFalse(repository.ExistsByName("Blitz", excludeRuleId: rule.Id));
        Assert.IsFalse(repository.ExistsByName("Rápida"));
    }

    // "Estándar" viene sembrada por la migración: los tests usan otros nombres.
    private static EloRule BlitzRule(string name = "Blitz") => new() { Name = name, KFactor = 48 };
}