using FarmeORT.Domain;

namespace FarmeORT.Models.AuditLogs;

public sealed record AuditLogResponse(
    int Id,
    DateTimeOffset OccurredAt,
    AuditEntityType EntityName,
    int EntityId,
    string Description,
    string ResponsibleUser)
{
    public static AuditLogResponse FromEntity(AuditLog log, TimeZoneInfo zone) => new(
        log.Id,
        TimeZoneInfo.ConvertTime(new DateTimeOffset(log.OccurredAt), zone),
        log.EntityType,
        log.EntityId,
        log.Description,
        log.ResponsibleUser);
}