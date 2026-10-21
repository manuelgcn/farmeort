using FarmeORT.Domain;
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

    private static EloRule BlitzRule() => new() { Name = "Blitz", KFactor = 48 };
}
