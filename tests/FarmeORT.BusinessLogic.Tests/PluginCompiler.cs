using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace FarmeORT.BusinessLogic.Tests;

// Compila plugins con dependencias que el proceso de test no tiene cargadas.
internal static class PluginCompiler
{
    public static string Compile(string assemblyName, string source, string outputFolder, params string[] references)
    {
        var platformReferences = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        var compilation = CSharpCompilation.Create(
            assemblyName,
            [CSharpSyntaxTree.ParseText(source)],
            platformReferences.Concat(references).Select(path => MetadataReference.CreateFromFile(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        Directory.CreateDirectory(outputFolder);
        var outputPath = Path.Combine(outputFolder, $"{assemblyName}.dll");
        var result = compilation.Emit(outputPath);
        Assert.IsTrue(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        return outputPath;
    }
}
