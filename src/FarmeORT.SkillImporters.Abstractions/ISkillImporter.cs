namespace FarmeORT.SkillImporters.Abstractions;

public interface ISkillImporter
{
    string Name { get; }

    IReadOnlyList<ImporterParameter> Parameters { get; }

    IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments);
}
