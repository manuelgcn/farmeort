using System.Collections.Concurrent;
using System.Reflection;

using FarmeORT.IBusinessLogic;
using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.BusinessLogic;

public sealed class PluginSkillImporterProvider(string pluginsPath) : ISkillImporterProvider
{
    // Cada carga desde bytes deja un assembly en memoria; por eso se recarga solo si cambió el archivo.
    private readonly ConcurrentDictionary<(string Path, DateTime LastWrite), Type[]> loadedTypes = new();

    public IReadOnlyList<ISkillImporter> GetImporters()
    {
        if (!Directory.Exists(pluginsPath))
        {
            return [];
        }

        return Directory.GetFiles(pluginsPath, "*.dll")
            .SelectMany(path => loadedTypes.GetOrAdd((path, File.GetLastWriteTimeUtc(path)), key => LoadTypes(key.Path)))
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
        catch (Exception exception) when (exception is BadImageFormatException or ReflectionTypeLoadException)
        {
            return [];
        }
    }
}