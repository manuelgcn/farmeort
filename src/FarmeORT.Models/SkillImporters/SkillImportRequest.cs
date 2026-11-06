namespace FarmeORT.Models.SkillImporters;

public sealed record SkillImportRequest(Dictionary<string, string?>? Arguments)
{
    // Un argumento en null es como no enviarlo: el servicio exige los obligatorios.
    public IReadOnlyDictionary<string, string> ToArguments() =>
        (Arguments ?? []).Where(argument => argument.Value is not null).ToDictionary(argument => argument.Key, argument => argument.Value!);
}
