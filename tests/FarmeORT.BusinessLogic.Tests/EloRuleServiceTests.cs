using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IDataAccess;

using Moq;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class EloRuleServiceTests
{
    private readonly Mock<IEloRuleRepository> repository = new();
    private readonly EloRuleService service;

    public EloRuleServiceTests()
    {
        service = new EloRuleService(repository.Object);
    }

    [TestMethod]
    public void CreateAddsRuleToRepository()
    {
        var rule = BlitzRule();
        repository.Setup(r => r.Add(rule)).Returns(rule);

        var createdRule = service.Create(rule);

        Assert.AreSame(rule, createdRule);
        repository.Verify(r => r.Add(rule), Times.Once);
    }

    [TestMethod]
    public void CreateWithDuplicateNameThrows()
    {
        repository.Setup(r => r.ExistsByName("Blitz", null)).Returns(true);

        Assert.ThrowsExactly<EloRuleNameAlreadyExistsException>(() => service.Create(BlitzRule()));
        repository.Verify(r => r.Add(It.IsAny<EloRule>()), Times.Never);
    }

    [TestMethod]
    public void GetByIdReturnsStoredRule()
    {
        var rule = BlitzRule();
        repository.Setup(r => r.GetById(1)).Returns(rule);

        Assert.AreSame(rule, service.GetById(1));
    }

    [TestMethod]
    public void GetByIdOfMissingRuleThrows()
    {
        Assert.ThrowsExactly<EloRuleNotFoundException>(() => service.GetById(9999));
    }

    [TestMethod]
    public void GetAllReturnsEveryStoredRule()
    {
        var rules = new[] { StandardRule(), BlitzRule() };
        repository.Setup(r => r.GetAll()).Returns(rules);

        CollectionAssert.AreEqual(rules, service.GetAll().ToArray());
    }

    [TestMethod]
    public void UpdateReplacesNameAndKFactorOfStoredRule()
    {
        var storedRule = StandardRule();
        repository.Setup(r => r.GetById(1)).Returns(storedRule);

        var updatedRule = service.Update(1, BlitzRule());

        Assert.AreSame(storedRule, updatedRule);
        Assert.AreEqual("Blitz", updatedRule.Name);
        Assert.AreEqual(48, updatedRule.KFactor);
        repository.Verify(r => r.Update(storedRule), Times.Once);
    }

    [TestMethod]
    public void UpdateOfMissingRuleThrows()
    {
        Assert.ThrowsExactly<EloRuleNotFoundException>(() => service.Update(9999, BlitzRule()));
        repository.Verify(r => r.Update(It.IsAny<EloRule>()), Times.Never);
    }

    [TestMethod]
    public void UpdateWithNameOfAnotherRuleThrowsAndLeavesRuleUnchanged()
    {
        var storedRule = StandardRule();
        repository.Setup(r => r.GetById(1)).Returns(storedRule);
        repository.Setup(r => r.ExistsByName("Blitz", 1)).Returns(true);

        Assert.ThrowsExactly<EloRuleNameAlreadyExistsException>(() => service.Update(1, BlitzRule()));
        Assert.AreEqual("Estándar", storedRule.Name);
        Assert.AreEqual(32, storedRule.KFactor);
        repository.Verify(r => r.Update(It.IsAny<EloRule>()), Times.Never);
    }

    private static EloRule BlitzRule() => new() { Name = "Blitz", KFactor = 48 };

    private static EloRule StandardRule() => new() { Name = "Estándar", KFactor = 32 };
}
