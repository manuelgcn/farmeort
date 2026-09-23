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

    [TestMethod]
    public void PostReturnsCreatedSkillWithItsLocation()
    {
        service.Setup(s => s.Create(It.Is<Skill>(skill => HasAuraFarmingAttributes(skill))))
            .Returns(AuraFarmingSkill());
        var request = new SkillRequest(
            "AURA01",
            "Aura farming",
            "Posar con calma absoluta mientras todo explota",
            SkillCategory.Gestual,
            3);

        var result = controller.Create(request);

        Assert.IsInstanceOfType<CreatedAtActionResult>(result);
        var createdResult = (CreatedAtActionResult)result;
        Assert.AreEqual(nameof(SkillsController.GetById), createdResult.ActionName);
        Assert.AreEqual(1, createdResult.RouteValues!["id"]);
        Assert.AreEqual(AuraFarmingResponse(), createdResult.Value);
    }

    [TestMethod]
    public void PutReturnsUpdatedSkill()
    {
        service.Setup(s => s.Update(1, It.Is<Skill>(skill => HasAuraFarmingAttributes(skill))))
            .Returns(AuraFarmingSkill());
        var request = new SkillRequest(
            "AURA01",
            "Aura farming",
            "Posar con calma absoluta mientras todo explota",
            SkillCategory.Gestual,
            3);

        var result = controller.Update(1, request);

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual(AuraFarmingResponse(), ((OkObjectResult)result).Value);
    }

    private static bool HasAuraFarmingAttributes(Skill skill) =>
        skill.Code == "AURA01" &&
        skill.Name == "Aura farming" &&
        skill.Description == "Posar con calma absoluta mientras todo explota" &&
        skill.Category == SkillCategory.Gestual &&
        skill.Difficulty == 3;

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