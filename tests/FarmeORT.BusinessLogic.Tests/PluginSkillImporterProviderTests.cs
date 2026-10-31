using FarmeORT.SkillImporters.Abstractions;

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

    [TestMethod]
    public void ImporterCopiedToPluginsFolderIsDetected()
    {
        CopyToPlugins(typeof(FakeSkillImporter).Assembly.Location);
        var provider = new PluginSkillImporterProvider(pluginsPath);

        var importers = provider.GetImporters();

        Assert.IsTrue(importers.Any(importer => importer.Name == FakeSkillImporter.ImporterName));
    }

    [TestMethod]
    public void FileThatIsNotAnAssemblyIsIgnored()
    {
        CopyToPlugins(typeof(FakeSkillImporter).Assembly.Location);
        File.WriteAllText(Path.Combine(pluginsPath, "NotAnAssembly.dll"), "no soy un assembly");
        var provider = new PluginSkillImporterProvider(pluginsPath);

        var importers = provider.GetImporters();

        Assert.IsTrue(importers.Any(importer => importer.Name == FakeSkillImporter.ImporterName));
    }

    [TestMethod]
    public void AssemblyWithoutImportersAddsNoImporters()
    {
        CopyToPlugins(typeof(Domain.Skill).Assembly.Location);
        var provider = new PluginSkillImporterProvider(pluginsPath);

        Assert.IsEmpty(provider.GetImporters());
    }

    [TestMethod]
    public void ImporterWithoutParameterlessConstructorIsIgnored()
    {
        CopyToPlugins(typeof(FakeSkillImporter).Assembly.Location);
        var provider = new PluginSkillImporterProvider(pluginsPath);

        var importers = provider.GetImporters();

        Assert.AreEqual(FakeSkillImporter.ImporterName, importers.Single().Name);
    }

    [TestMethod]
    public void ImporterCopiedAfterFirstRequestIsDetectedWithoutRestarting()
    {
        var provider = new PluginSkillImporterProvider(pluginsPath);
        provider.GetImporters();

        CopyToPlugins(typeof(FakeSkillImporter).Assembly.Location);

        Assert.IsTrue(provider.GetImporters().Any(importer => importer.Name == FakeSkillImporter.ImporterName));
    }

    [TestMethod]
    public void LoadedPluginFileIsNotLocked()
    {
        CopyToPlugins(typeof(FakeSkillImporter).Assembly.Location);
        var provider = new PluginSkillImporterProvider(pluginsPath);
        provider.GetImporters();

        File.Delete(Path.Combine(pluginsPath, Path.GetFileName(typeof(FakeSkillImporter).Assembly.Location)));
    }

    // Una segunda copia del contrato tendría otro ISkillImporter, y ningún plugin sería asignable al de la aplicación.
    [TestMethod]
    public void ContractCopiedWithPluginIsNotLoadedAgain()
    {
        var contractAssembly = typeof(ISkillImporter).Assembly;
        CopyToPlugins(typeof(FakeSkillImporter).Assembly.Location);
        CopyToPlugins(contractAssembly.Location);
        var provider = new PluginSkillImporterProvider(pluginsPath);

        var importers = provider.GetImporters();

        Assert.IsTrue(importers.Any(importer => importer.Name == FakeSkillImporter.ImporterName));
        Assert.AreEqual(1, AppDomain.CurrentDomain.GetAssemblies()
            .Count(assembly => assembly.GetName().Name == contractAssembly.GetName().Name));
    }

    [TestMethod]
    public void UnchangedPluginIsNotLoadedAgainOnNextRequest()
    {
        CopyToPlugins(typeof(FakeSkillImporter).Assembly.Location);
        var provider = new PluginSkillImporterProvider(pluginsPath);

        var first = provider.GetImporters().Single();
        var second = provider.GetImporters().Single();

        Assert.AreSame(first.GetType().Assembly, second.GetType().Assembly);
    }

    [TestMethod]
    public void LoadedImporterReturnsItsSkillsThroughTheContract()
    {
        CopyToPlugins(typeof(FakeSkillImporter).Assembly.Location);
        var importer = new PluginSkillImporterProvider(pluginsPath).GetImporters().Single();

        var skill = importer.Import(new Dictionary<string, string> { ["path"] = "skills.json" }).Single();

        Assert.AreEqual(new ImportedSkill("FIRE1", "Bola de fuego", "Lanza una bola de fuego", "Ataque", "3"), skill);
    }

    private void CopyToPlugins(string assemblyPath)
    {
        Directory.CreateDirectory(pluginsPath);
        File.Copy(assemblyPath, Path.Combine(pluginsPath, Path.GetFileName(assemblyPath)));
    }
}