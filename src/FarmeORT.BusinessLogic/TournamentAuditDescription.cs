using FarmeORT.Domain;

namespace FarmeORT.BusinessLogic;

internal static class TournamentAuditDescription
{
    public static List<string> DescribeChanges(Tournament before, Tournament after, EloRule rule)
    {
        var differences = new List<string>();
        AuditDescription.AddChange(differences, "Código", before.Code, after.Code);
        AuditDescription.AddChange(differences, "Nombre", before.Name, after.Name);
        AuditDescription.AddChange(differences, "Descripción", before.Description, after.Description);
        AuditDescription.AddChange(differences, "Fecha de inicio", $"{before.StartDate:yyyy-MM-dd}", $"{after.StartDate:yyyy-MM-dd}");
        AuditDescription.AddChange(differences, "Fecha de fin", $"{before.EndDate:yyyy-MM-dd}", $"{after.EndDate:yyyy-MM-dd}");
        AuditDescription.AddChange(differences, "Cupo", before.Capacity, after.Capacity);
        if (before.EloRuleId != after.EloRuleId)
        {
            AuditDescription.AddChange(differences, "Regla ELO", DescribeRule(before.EloRuleId, before.EloRule), DescribeRule(rule.Id, rule));
        }

        return differences;
    }

    private static string DescribeRule(int id, EloRule? rule) =>
        rule is null ? $"#{id}" : $"{rule.Name} (#{id})";

    // La descripción dice qué cambió; el motivo, por qué (foro 15/10).
    public static string StatusChange(TournamentStatus before, TournamentStatus after, string? reason = null) =>
        $"Se cambió el estado del torneo: {StatusLabel(before)} → {StatusLabel(after)}."
        + (reason is null ? string.Empty : $" Motivo: {reason.TrimEnd('.')}.");

    private static string StatusLabel(TournamentStatus status) => status switch
    {
        TournamentStatus.Open => "Abierto",
        TournamentStatus.InProgress => "En curso",
        TournamentStatus.Finished => "Finalizado",
        TournamentStatus.Cancelled => "Cancelado",
        TournamentStatus.Suspended => "Suspendido",
        _ => status.ToString(),
    };
}