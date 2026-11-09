using FarmeORT.Domain;
using FarmeORT.IDataAccess;

using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess;

public sealed class AuditLogRepository(FarmeORTContext context) : IAuditLogRepository
{
    public AuditLog Add(AuditLog auditLog)
    {
        context.AuditLogs.Add(auditLog);
        context.SaveChanges();
        return auditLog;
    }

    public AuditLog? GetById(int id) => context.AuditLogs.FirstOrDefault(log => log.Id == id);

    public IReadOnlyList<AuditLog> Find(AuditEntityType entityType, int entityId, DateTime fromUtc, DateTime toUtc) =>
        context.AuditLogs
            .AsNoTracking()
            .Where(log => log.EntityType == entityType && log.EntityId == entityId)
            .Where(log => log.OccurredAt >= fromUtc && log.OccurredAt < toUtc)
            .OrderByDescending(log => log.OccurredAt)
            .ThenBy(log => log.Id)
            .ToList();
}
