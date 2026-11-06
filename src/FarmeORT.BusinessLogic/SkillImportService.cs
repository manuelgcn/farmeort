using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.BusinessLogic;

public sealed class SkillImportService(ISkillImporterProvider provider, ISkillService skills) : ISkillImportService
{
    public IReadOnlyList<ISkillImporter> GetImporters() => provider.GetImporters();

    public SkillImportResult Import(string importerName, IReadOnlyDictionary<string, string> arguments, User responsibleUser)
    {
        var importer = GetImporter(importerName);
        EnsureRequiredArgumentsArePresent(importer, arguments);

        return new SkillImportResult(0, []);
    }

    private static void EnsureRequiredArgumentsArePresent(ISkillImporter importer, IReadOnlyDictionary<string, string> arguments)
    {
        var missing = importer.Parameters.FirstOrDefault(parameter =>
            parameter.Required && string.IsNullOrWhiteSpace(arguments.GetValueOrDefault(parameter.Name)));

        if (missing is not null)
        {
            throw new ValidationException($"Falta el argumento obligatorio '{missing.Name}' ({missing.Label}).");
        }
    }

    private ISkillImporter GetImporter(string name) =>
        provider.GetImporters().FirstOrDefault(importer => importer.Name == name)
            ?? throw new SkillImporterNotFoundException($"No existe un importador de skills llamado '{name}'.");
}
