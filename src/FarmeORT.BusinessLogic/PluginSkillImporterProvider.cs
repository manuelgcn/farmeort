using System.Reflection;
using FarmeORT.IBusinessLogic;
using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.BusinessLogic;

public sealed class PluginSkillImporterProvider(string pluginsPath) : ISkillImporterProvider
{
    public IReadOnlyList<ISkillImporter> GetImporters()
    {
        if (!Directory.Exists(pluginsPath))
        {
            return [];
        }

        return Directory.GetFiles(pluginsPath, "*.dll")
            .Select(path => Assembly.Load(File.ReadAllBytes(path)))
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => typeof(ISkillImporter).IsAssignableFrom(type) && !type.IsAbstract)
            .Select(type => (ISkillImporter)Activator.CreateInstance(type)!)
            .ToList();
    }
}
