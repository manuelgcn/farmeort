using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.Skills;
using FarmeORT.WebApi.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using FarmeORT.WebApi.Filters;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class SkillsControllerTests
{
    private const string AuraFarmingDescription = "Posar con calma absoluta mientras todo explota";

    private readonly Mock<ISkillService> service = new();
    private readonly SkillsController controller;

    public SkillsControllerTests()
    {
        controller = new SkillsController(service.Object) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = new User("Ada", "Admin", "ada@test.local", "Ada", "hash", new DateTime(1990, 1, 1), Role.Administrator) { Id = 7 };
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
        service.Setup(s => s.Create(It.Is<SkillCreation>(skill => skill.Code == "AURA01"), It.Is<User>(u => u.Id == 7), null))
            .Returns(AuraFarmingSkill());

        var result = controller.Create(AuraFarmingRequest());

        Assert.IsInstanceOfType<CreatedAtActionResult>(result);
        var createdResult = (CreatedAtActionResult)result;
        Assert.AreEqual(nameof(SkillsController.GetById), createdResult.ActionName);
        Assert.AreEqual(1, createdResult.RouteValues!["id"]);
        Assert.AreEqual(AuraFarmingResponse(), createdResult.Value);
    }

    [TestMethod]
    public void PutReturnsUpdatedSkill()
    {
        service.Setup(s => s.Update(1, It.Is<Skill>(skill => HasAuraFarmingAttributes(skill)), It.Is<User>(u => u.Id == 7)))
            .Returns(AuraFarmingSkill());

        var result = controller.Update(1, AuraFarmingRequest());

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual(AuraFarmingResponse(), ((OkObjectResult)result).Value);
    }

    [TestMethod]
    public void PatchReturnsSkillWithItsNewState()
    {
        var deactivatedSkill = AuraFarmingSkill();
        deactivatedSkill.Deactivate();
        service.Setup(s => s.SetActive(1, false, It.Is<User>(u => u.Id == 7))).Returns(deactivatedSkill);

        var result = controller.SetActive(1, new SetSkillActiveRequest(false));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        Assert.AreEqual(AuraFarmingResponse() with { IsActive = false }, ((OkObjectResult)result).Value);
    }

    [TestMethod]
    public void PatchWithoutStateThrows()
    {
        Assert.ThrowsExactly<ValidationException>(() => controller.SetActive(1, new SetSkillActiveRequest(null)));
        service.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void GetAllFiltersByQueryParametersAndReturnsSkills()
    {
        var expectedFilter = new SkillFilter(IsActive: true, SkillCategory.Gestual, Difficulty: 3, Name: "aura");
        service.Setup(s => s.GetAll(expectedFilter)).Returns([AuraFarmingSkill()]);

        var result = controller.GetAll(active: true, category: SkillCategory.Gestual, difficulty: 3, name: "aura");

        Assert.IsInstanceOfType<OkObjectResult>(result);
        var responses = (IEnumerable<SkillResponse>)((OkObjectResult)result).Value!;
        CollectionAssert.AreEqual(new[] { AuraFarmingResponse() }, responses.ToList());
    }

    private static bool HasAuraFarmingAttributes(Skill skill) =>
        skill.Code == "AURA01" &&
        skill.Name == "Aura farming" &&
        skill.Description == AuraFarmingDescription &&
        skill.Category == SkillCategory.Gestual &&
        skill.Difficulty == 3;

    private static SkillRequest AuraFarmingRequest() =>
        new("AURA01", "Aura farming", AuraFarmingDescription, SkillCategory.Gestual, 3);

    private static Skill AuraFarmingSkill() => new()
    {
        Id = 1,
        Code = "AURA01",
        Name = "Aura farming",
        Description = AuraFarmingDescription,
        Category = SkillCategory.Gestual,
        Difficulty = 3,
    };

    private static SkillResponse AuraFarmingResponse() =>
        new(1, "AURA01", "Aura farming", AuraFarmingDescription, SkillCategory.Gestual, 3, true);
}