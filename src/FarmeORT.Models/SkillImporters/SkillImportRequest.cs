namespace FarmeORT.Models.SkillImporters;

public sealed record SkillImportRequest(Dictionary<string, string?>? Arguments)
{
    public IReadOnlyDictionary<string, string> ToArguments() => throw new NotImplementedException();
}
