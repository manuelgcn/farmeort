using FarmeORT.Domain;

namespace FarmeORT.BusinessLogic;

internal static class TournamentAuditDescription
{
    public static List<string> DescribeChanges(Tournament before, Tournament after, EloRule rule)
    {
        var differences = new List<string>();
        AddChange(differences, "Código", before.Code, after.Code);
        AddChange(differences, "Nombre", before.Name, after.Name);
        AddChange(differences, "Descripción", before.Description, after.Description);
        AddChange(differences, "Fecha de inicio", $"{before.StartDate:yyyy-MM-dd}", $"{after.StartDate:yyyy-MM-dd}");
        AddChange(differences, "Fecha de fin", $"{before.EndDate:yyyy-MM-dd}", $"{after.EndDate:yyyy-MM-dd}");
        AddChange(differences, "Cupo", before.Capacity, after.Capacity);
        AddChange(differences, "Organizador (id)", before.OrganizerId, after.OrganizerId);
        if (before.EloRuleId != after.EloRuleId)
        {
            AddChange(differences, "Regla ELO", DescribeRule(before.EloRuleId, before.EloRule), DescribeRule(rule.Id, rule));
        }

        return differences;
    }

    private static string DescribeRule(int id, EloRule? rule) =>
        rule is null ? $"#{id}" : $"{rule.Name} (#{id})";

    private static void AddChange<T>(List<string> differences, string label, T before, T after)
    {
        if (!EqualityComparer<T>.Default.Equals(before, after))
        {
            differences.Add($"{label}: '{before}' → '{after}'");
        }
    }

    public static string StatusChange(TournamentStatus before, TournamentStatus after) =>
        $"Se cambió el estado del torneo: {StatusLabel(before)} → {StatusLabel(after)}.";

    private static string StatusLabel(TournamentStatus status) => status switch
    {
        TournamentStatus.Open => "Abierto",
        TournamentStatus.InProgress => "En curso",
        TournamentStatus.Finished => "Finalizado",
        TournamentStatus.Cancelled => "Cancelado",
        _ => status.ToString(),
    };
}