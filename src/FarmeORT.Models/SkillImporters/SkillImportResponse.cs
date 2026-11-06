using FarmeORT.IBusinessLogic;

namespace FarmeORT.Models.SkillImporters;

public sealed record SkillImportResponse(int Imported, IReadOnlyList<RejectedSkillResponse> Rejected)
{
    public static SkillImportResponse FromResult(SkillImportResult result) => new(
        result.Imported,
        result.Rejected.Select(rejected => new RejectedSkillResponse(rejected.Position, rejected.Code, rejected.Reason)).ToList());
}

public sealed record RejectedSkillResponse(int Position, string? Code, string Reason);
