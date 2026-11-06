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

        var imported = 0;
        var rejected = new List<RejectedSkill>();
        foreach (var (item, index) in ReadSource(importer, arguments).Select((item, index) => (item, index)))
        {
            // Afuera de la transacción de la skill, ya revertida. Otro fallo no es un rechazo y corta el lote.
            try
            {
                skills.Create(ToCreation(item), responsibleUser, importer.Name);
                imported++;
            }
            catch (Exception exception) when (exception is ValidationException or BusinessRuleException)
            {
                rejected.Add(new RejectedSkill(index + 1, item?.Code, exception.Message));
            }
        }

        return new SkillImportResult(imported, rejected);
    }

    private static IReadOnlyList<ImportedSkill> ReadSource(ISkillImporter importer, IReadOnlyDictionary<string, string> arguments)
    {
        try
        {
            return importer.Import(arguments) ?? [];
        }
        catch (SkillImportSourceException exception)
        {
            throw new SkillImportSourceUnreadableException($"El importador '{importer.Name}' no pudo leer la fuente: {exception.Message}");
        }
    }

    // Los plugins son código de terceros: un elemento nulo llega al alta como una skill sin datos.
    private static SkillCreation ToCreation(ImportedSkill? item) =>
        new(
            item?.Code,
            item?.Name,
            item?.Description,
            ToCategory(item?.Category),
            int.TryParse(item?.Difficulty, out var difficulty) ? difficulty : null);

    private static void EnsureRequiredArgumentsArePresent(ISkillImporter importer, IReadOnlyDictionary<string, string> arguments)
    {
        var missing = importer.Parameters.FirstOrDefault(parameter =>
            parameter.Required && string.IsNullOrWhiteSpace(arguments.GetValueOrDefault(parameter.Name)));

        if (missing is not null)
        {
            throw new ValidationException($"Falta el argumento obligatorio '{missing.Name}' ({missing.Label}).");
        }
    }

    // Enum.TryParse acepta "1" y "Gestual, Vocal": valores que el alta por JSON de 2.2 no da por una categoría.
    private static SkillCategory? ToCategory(string? text) =>
        Enum.GetValues<SkillCategory>()
            .Where(category => category.ToString().Equals(text?.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(category => (SkillCategory?)category)
            .FirstOrDefault();

    private ISkillImporter GetImporter(string name) =>
        provider.GetImporters().FirstOrDefault(importer => importer.Name == name)
            ?? throw new SkillImporterNotFoundException($"No existe un importador de skills llamado '{name}'.");
}
