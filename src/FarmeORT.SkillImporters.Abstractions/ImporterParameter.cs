namespace FarmeORT.SkillImporters.Abstractions;

public sealed record ImporterParameter(string Name, string Label, ImporterParameterType Type, bool Required);
