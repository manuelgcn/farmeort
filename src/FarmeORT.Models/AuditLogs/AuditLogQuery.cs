using FarmeORT.Domain;
using FarmeORT.Exceptions;

namespace FarmeORT.Models.AuditLogs;

public sealed record AuditLogQuery
{
    public AuditEntityType EntityName { get; init; }

    public int? EntityId { get; init; }

    public DateTime From { get; init; }

    public DateTime To { get; init; }

    public int RequireEntityId() => EntityId ?? throw new ValidationException("El filtro 'entityId' es obligatorio.");
}