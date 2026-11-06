using FarmeORT.SkillImporters.Abstractions;

namespace FarmeORT.Models.SkillImporters;

public sealed record SkillImporterResponse(string Name, IReadOnlyList<SkillImporterParameterResponse> Parameters)
{
    public static SkillImporterResponse FromImporter(ISkillImporter importer) => new(
        importer.Name,
        importer.Parameters
            .Select(parameter => new SkillImporterParameterResponse(parameter.Name, parameter.Label, parameter.Type, parameter.Required))
            .ToList());
}

public sealed record SkillImporterParameterResponse(string Name, string Label, ImporterParameterType Type, bool Required);
