using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class PluginSkillImporterProviderTests
{
    private readonly string pluginsPath = Path.Combine(Path.GetTempPath(), $"farmeort-plugins-{Guid.NewGuid()}");

    private string DependenciesPath => $"{pluginsPath}-dependencies";

    [TestCleanup]
    public void DeletePluginsFolder()
    {
        foreach (var folder in new[] { pluginsPath, DependenciesPath }.Where(Directory.Exists))
        {
            Directory.Delete(folder, recursive: true);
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

    [TestMethod]
    public void PluginWithMissingDependencyDoesNotHideOtherImporters()
    {
        var dependencyPath = PluginCompiler.Compile("MissingDependency", BaseImporterSource, DependenciesPath,
            typeof(ISkillImporter).Assembly.Location);
        PluginCompiler.Compile("BrokenPlugin", DerivedImporterSource("Broken"), pluginsPath, dependencyPath);
        CopyToPlugins(typeof(FakeSkillImporter).Assembly.Location);
        var provider = new PluginSkillImporterProvider(pluginsPath);

        var importers = provider.GetImporters();

        Assert.AreEqual(FakeSkillImporter.ImporterName, importers.Single().Name);
    }

    [TestMethod]
    public void ImporterWithPrivateDependencyInPluginsFolderIsDetected()
    {
        var dependencyPath = PluginCompiler.Compile("PrivateDependency", BaseImporterSource, pluginsPath,
            typeof(ISkillImporter).Assembly.Location);
        PluginCompiler.Compile("PluginWithDependency", DerivedImporterSource("WithDependency"), pluginsPath, dependencyPath);
        var provider = new PluginSkillImporterProvider(pluginsPath);

        var importers = provider.GetImporters();

        Assert.AreEqual("WithDependency", importers.Single().Name);
    }

    [TestMethod]
    public void ImporterWhoseConstructorFailsDoesNotHideOtherImporters()
    {
        PluginCompiler.Compile("ThrowingPlugin", BaseImporterSource + """

            public sealed class ThrowingImporter : BaseImporter
            {
                public ThrowingImporter() => throw new System.InvalidOperationException("Falta una dependencia.");

                public override string Name => "Throwing";
            }
            """, pluginsPath, typeof(ISkillImporter).Assembly.Location);
        CopyToPlugins(typeof(FakeSkillImporter).Assembly.Location);
        var provider = new PluginSkillImporterProvider(pluginsPath);

        var importers = provider.GetImporters();

        Assert.AreEqual(FakeSkillImporter.ImporterName, importers.Single().Name);
    }

    [TestMethod]
    public void OpenGenericImporterIsIgnored()
    {
        PluginCompiler.Compile("GenericPlugin", BaseImporterSource + """

            public sealed class GenericImporter<T> : BaseImporter
            {
                public override string Name => "Generic";
            }
            """, pluginsPath, typeof(ISkillImporter).Assembly.Location);
        CopyToPlugins(typeof(FakeSkillImporter).Assembly.Location);
        var provider = new PluginSkillImporterProvider(pluginsPath);

        var importers = provider.GetImporters();

        Assert.AreEqual(FakeSkillImporter.ImporterName, importers.Single().Name);
    }

    private const string BaseImporterSource = """
        using System.Collections.Generic;
        using FarmeORT.SkillImporters.Abstractions;

        public abstract class BaseImporter : ISkillImporter
        {
            public abstract string Name { get; }

            public IReadOnlyList<ImporterParameter> Parameters => [];

            public IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments) => [];
        }
        """;

    private static string DerivedImporterSource(string name) => $$"""
        public sealed class DerivedImporter : BaseImporter
        {
            public override string Name => "{{name}}";
        }
        """;

    private void CopyToPlugins(string assemblyPath)
    {
        Directory.CreateDirectory(pluginsPath);
        File.Copy(assemblyPath, Path.Combine(pluginsPath, Path.GetFileName(assemblyPath)));
    }
}