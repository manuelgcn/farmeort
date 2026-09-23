using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Skills;
using FarmeORT.WebApi.Controllers;

using Microsoft.AspNetCore.Mvc;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class SkillsControllerTests
{
    private readonly Mock<ISkillService> service = new();
    private readonly SkillsController controller;

    public SkillsControllerTests()
    {
        controller = new SkillsController(service.Object);
    }

    [TestMethod]
    public void GetByIdReturnsSkillResponse()
    {
        service.Setup(s => s.GetById(1)).Returns(AuraFarmingSkill());

        var result = controller.GetById(1);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual(AuraFarmingResponse(), ((OkObjectResult)result).Value);
    }

    private static Skill AuraFarmingSkill() => new()
    {
        Id = 1,
        Code = "AURA01",
        Name = "Aura farming",
        Description = "Posar con calma absoluta mientras todo explota",
        Category = SkillCategory.Gestual,
        Difficulty = 3,
    };

    private static SkillResponse AuraFarmingResponse() => new(
        1,
        "AURA01",
        "Aura farming",
        "Posar con calma absoluta mientras todo explota",
        SkillCategory.Gestual,
        3,
        true);
}