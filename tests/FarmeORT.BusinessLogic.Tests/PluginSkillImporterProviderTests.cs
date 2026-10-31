namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class PluginSkillImporterProviderTests
{
    private readonly string pluginsPath = Path.Combine(Path.GetTempPath(), $"farmeort-plugins-{Guid.NewGuid()}");

    [TestCleanup]
    public void DeletePluginsFolder()
    {
        if (Directory.Exists(pluginsPath))
        {
            Directory.Delete(pluginsPath, recursive: true);
        }
    }

    [TestMethod]
    public void MissingPluginsFolderReturnsNoImporters()
    {
        var provider = new PluginSkillImporterProvider(pluginsPath);

        Assert.IsEmpty(provider.GetImporters());
    }
}
