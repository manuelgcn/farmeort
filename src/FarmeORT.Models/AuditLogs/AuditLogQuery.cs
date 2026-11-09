using FarmeORT.Domain;
using FarmeORT.Exceptions;

namespace FarmeORT.Models.AuditLogs;

public sealed record AuditLogQuery
{
    public string? EntityName { get; init; }

    public int? EntityId { get; init; }

    public DateTime From { get; init; }

    public DateTime To { get; init; }

    public AuditEntityType ParseEntityName() => EntityName switch
    {
        nameof(AuditEntityType.Skill) => AuditEntityType.Skill,
        nameof(AuditEntityType.Tournament) => AuditEntityType.Tournament,
        _ => throw new ValidationException("El filtro 'entityName' debe ser Skill o Tournament."),
    };

    public int RequireEntityId() => EntityId ?? throw new ValidationException("El filtro 'entityId' es obligatorio.");
}