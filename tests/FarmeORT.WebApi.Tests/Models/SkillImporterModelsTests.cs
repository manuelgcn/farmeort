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
}
