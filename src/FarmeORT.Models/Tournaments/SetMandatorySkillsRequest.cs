namespace FarmeORT.Models.Tournaments;

public sealed record SetMandatorySkillsRequest(List<int>? SkillIds)
{
    public List<int> ToSkillIds() => SkillIds!;
}
