using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.Models.SkillImporters;
using FarmeORT.SkillImporters.Abstractions;
using FarmeORT.WebApi.Controllers;
using FarmeORT.WebApi.Filters;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Moq;

namespace FarmeORT.WebApi.Tests.Controllers;

[TestClass]
public sealed class SkillImportersControllerTests
{
    private readonly Mock<ISkillImportService> service = new();
    private readonly SkillImportersController controller;
    private readonly User administrator =
        new("Ada", "Admin", "ada@farmeort.local", "ada", "hash", new DateTime(1990, 1, 1), Role.Administrator) { Id = 7 };

    public SkillImportersControllerTests()
    {
        controller = new SkillImportersController(service.Object);
        controller.ControllerContext.HttpContext = new DefaultHttpContext();
        controller.HttpContext.Items[AuthenticatedUserContext.UserKey] = administrator;
    }

    [TestMethod]
    public void GetAllReturnsEachImporterWithTheParametersItDeclares()
    {
        var importer = new Mock<ISkillImporter>();
        importer.Setup(i => i.Name).Returns("Json");
        importer.Setup(i => i.Parameters)
            .Returns([new ImporterParameter("path", "Ruta del archivo", ImporterParameterType.Text, Required: true)]);
        service.Setup(s => s.GetImporters()).Returns([importer.Object]);

        var result = controller.GetAll();

        Assert.IsInstanceOfType<OkObjectResult>(result);
        var response = ((IEnumerable<SkillImporterResponse>)((OkObjectResult)result).Value!).Single();
        Assert.AreEqual("Json", response.Name);
        Assert.AreEqual(new SkillImporterParameterResponse("path", "Ruta del archivo", ImporterParameterType.Text, true), response.Parameters.Single());
    }

    [TestMethod]
    public void ImportPassesTheCurrentUserAndReturnsTheResult()
    {
        var arguments = new Dictionary<string, string?> { ["path"] = "skills.json" };
        service.Setup(s => s.Import("Json", It.Is<IReadOnlyDictionary<string, string>>(a => a["path"] == "skills.json"), administrator))
            .Returns(new SkillImportResult(1, [new RejectedSkill(2, "BAD", "Código inválido.")]));

        var result = controller.Import("Json", new SkillImportRequest(arguments));

        Assert.IsInstanceOfType<OkObjectResult>(result);
        var response = (SkillImportResponse)((OkObjectResult)result).Value!;
        Assert.AreEqual(1, response.Imported);
        Assert.AreEqual(new RejectedSkillResponse(2, "BAD", "Código inválido."), response.Rejected.Single());
    }
}
