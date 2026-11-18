using FarmeORT.Models.SkillImporters;

namespace FarmeORT.WebApi.Tests.Models;

[TestClass]
public sealed class SkillImporterModelsTests
{
    [TestMethod]
    public void RequestWithoutArgumentsHasNone()
    {
        Assert.IsEmpty(new SkillImportRequest(null).ToArguments());
    }

    [TestMethod]
    public void RequestKeepsItsArgumentsAndDropsTheNullOnes()
    {
        var arguments = new SkillImportRequest(new Dictionary<string, string?> { ["path"] = "skills.json", ["encoding"] = null }).ToArguments();

        Assert.HasCount(1, arguments);
        Assert.AreEqual("skills.json", arguments["path"]);
    }
}