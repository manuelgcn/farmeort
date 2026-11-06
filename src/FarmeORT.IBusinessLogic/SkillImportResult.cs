namespace FarmeORT.IBusinessLogic;

public sealed record SkillImportResult(int Imported, IReadOnlyList<RejectedSkill> Rejected);

// Position cuenta desde 1 en el orden en que el importador leyó la fuente.
public sealed record RejectedSkill(int Position, string? Code, string Reason);
