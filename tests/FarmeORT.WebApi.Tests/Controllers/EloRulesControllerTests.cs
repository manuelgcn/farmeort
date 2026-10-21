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

    [TestMethod]
    public void GetAllReturnsEveryRuleResponse()
    {
        service.Setup(s => s.GetAll()).Returns([new EloRule { Id = 1, Name = "Estándar", KFactor = 32 }, BlitzRule()]);

        var result = controller.GetAll();

        Assert.IsInstanceOfType<OkObjectResult>(result);
        CollectionAssert.AreEqual(
            new[] { new EloRuleResponse(1, "Estándar", 32), new EloRuleResponse(2, "Blitz", 48) },
            ((IEnumerable<EloRuleResponse>)((OkObjectResult)result).Value!).ToArray());
    }

    [TestMethod]
    public void PostReturnsCreatedRuleWithItsLocation()
    {
        service.Setup(s => s.Create(It.Is<EloRule>(rule => rule.Name == "Blitz" && rule.KFactor == 48)))
            .Returns(BlitzRule());

        var result = controller.Create(new EloRuleRequest("Blitz", 48));

        Assert.IsInstanceOfType<CreatedAtActionResult>(result);
        var createdResult = (CreatedAtActionResult)result;
        Assert.AreEqual(nameof(EloRulesController.GetById), createdResult.ActionName);
        Assert.AreEqual(2, createdResult.RouteValues!["id"]);
        Assert.AreEqual(new EloRuleResponse(2, "Blitz", 48), createdResult.Value);
    }

    [TestMethod]
    public void PutReturnsUpdatedRule()
    {
        service.Setup(s => s.Update(2, It.Is<EloRule>(rule => rule.Name == "Blitz" && rule.KFactor == 48)))
            .Returns(BlitzRule());

        var result = controller.Update(2, new EloRuleRequest("Blitz", 48));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual(new EloRuleResponse(2, "Blitz", 48), ((OkObjectResult)result).Value);
    }

    private static EloRule BlitzRule() => new() { Id = 2, Name = "Blitz", KFactor = 48 };
}
