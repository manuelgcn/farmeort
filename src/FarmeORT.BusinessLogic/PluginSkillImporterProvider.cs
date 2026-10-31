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
            .SelectMany(LoadTypes)
            .Where(type => typeof(ISkillImporter).IsAssignableFrom(type) && !type.IsAbstract
                && type.GetConstructor(Type.EmptyTypes) is not null)
            .Select(type => (ISkillImporter)Activator.CreateInstance(type)!)
            .ToList();
    }

    private static Type[] LoadTypes(string path)
    {
        try
        {
            if (AssemblyName.GetAssemblyName(path).Name == typeof(ISkillImporter).Assembly.GetName().Name)
            {
                return [];
            }

            return Assembly.Load(File.ReadAllBytes(path)).GetTypes();
        }
        catch (BadImageFormatException)
        {
            return [];
        }
    }
}
