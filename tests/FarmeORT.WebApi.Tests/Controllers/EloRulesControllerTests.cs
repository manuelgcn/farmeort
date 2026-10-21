using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.EloRules;
using FarmeORT.WebApi.Controllers;

using Microsoft.AspNetCore.Mvc;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class EloRulesControllerTests
{
    private readonly Mock<IEloRuleService> service = new();
    private readonly EloRulesController controller;

    public EloRulesControllerTests()
    {
        controller = new EloRulesController(service.Object);
    }

    [TestMethod]
    public void GetByIdReturnsRuleResponse()
    {
        service.Setup(s => s.GetById(2)).Returns(BlitzRule());

        var result = controller.GetById(2);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual(new EloRuleResponse(2, "Blitz", 48), ((OkObjectResult)result).Value);
    }

    private static EloRule BlitzRule() => new() { Id = 2, Name = "Blitz", KFactor = 48 };
}
