namespace FarmeORT.SkillImporters.Abstractions;

public interface ISkillImporter
{
    string Name { get; }

    IReadOnlyList<ImporterParameter> Parameters { get; }

    // Si no puede leer la fuente lanza SkillImportSourceException, cuyo mensaje ve el Administrador.
    // Cualquier otra excepción se trata como un error del importador: responde 500 y corta la importación.
    IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments);
}