using System.Collections.Concurrent;
using System.Reflection;

using FarmeORT.IBusinessLogic;
using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.BusinessLogic;

public sealed class PluginSkillImporterProvider : ISkillImporterProvider
{
    private readonly string pluginsPath;

    // Cada carga desde bytes deja un assembly en memoria; por eso se recarga solo si cambió el archivo.
    private readonly ConcurrentDictionary<(string Path, DateTime LastWrite), Assembly?> loadedAssemblies = new();

    public PluginSkillImporterProvider(string pluginsPath)
    {
        this.pluginsPath = pluginsPath;

        // Cada plugin queda en un contexto anónimo que no conoce la carpeta: sus dependencias propias se buscan en ella.
        AppDomain.CurrentDomain.AssemblyResolve += (_, args) => ResolveDependency(new AssemblyName(args.Name));
    }

    public IReadOnlyList<ISkillImporter> GetImporters()
    {
        if (!Directory.Exists(pluginsPath))
        {
            return [];
        }

        return Directory.GetFiles(pluginsPath, "*.dll")
            .Select(Load)
            .OfType<Assembly>()
            .SelectMany(LoadableTypes)
            .Where(type => typeof(ISkillImporter).IsAssignableFrom(type) && !type.IsAbstract && !type.ContainsGenericParameters
                && type.GetConstructor(Type.EmptyTypes) is not null)
            .Select(CreateImporter)
            .OfType<ISkillImporter>()
            .ToList();
    }

    private static ISkillImporter? CreateImporter(Type type)
    {
        try
        {
            return (ISkillImporter?)Activator.CreateInstance(type);
        }
        catch (TargetInvocationException)
        {
            return null;
        }
    }

    private Assembly? ResolveDependency(AssemblyName name)
    {
        var path = Path.Combine(pluginsPath, $"{name.Name}.dll");
        return File.Exists(path) ? Load(path) : null;
    }

    private Assembly? Load(string path) =>
        loadedAssemblies.GetOrAdd((path, File.GetLastWriteTimeUtc(path)), key => LoadFromBytes(key.Path));

    private static Assembly? LoadFromBytes(string path)
    {
        try
        {
            if (AssemblyName.GetAssemblyName(path).Name == typeof(ISkillImporter).Assembly.GetName().Name)
            {
                return null;
            }

            return Assembly.Load(File.ReadAllBytes(path));
        }
        catch (BadImageFormatException)
        {
            return null;
        }
    }

    private static Type[] LoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException)
        {
            return [];
        }
    }
}