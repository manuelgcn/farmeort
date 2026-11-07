using FarmeORT.Domain;

namespace FarmeORT.BusinessLogic;

internal static class TournamentAuditDescription
{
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
