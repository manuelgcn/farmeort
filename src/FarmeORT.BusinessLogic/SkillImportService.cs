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

        var items = importer.Import(arguments);
        foreach (var item in items)
        {
            skills.Create(ToCreation(item), responsibleUser, importer.Name);
        }

        return new SkillImportResult(items.Count, []);
    }

    private static SkillCreation ToCreation(ImportedSkill item) =>
        new(
            item.Code,
            item.Name,
            item.Description,
            Enum.TryParse<SkillCategory>(item.Category, ignoreCase: true, out var category) ? category : null,
            int.TryParse(item.Difficulty, out var difficulty) ? difficulty : null);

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
