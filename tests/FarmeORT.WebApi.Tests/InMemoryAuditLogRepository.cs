using System.Collections.Concurrent;

using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.WebApi.Tests;

internal sealed class InMemoryAuditLogRepository : IAuditLogRepository
{
    private readonly ConcurrentDictionary<int, AuditLog> logs = new();
    private int lastAssignedId;

    public AuditLog Add(AuditLog auditLog)
    {
        var id = Interlocked.Increment(ref lastAssignedId);
        // Simula la identidad generada por EF sin ampliar la API pública del dominio.
        typeof(AuditLog).GetProperty(nameof(AuditLog.Id))!.SetValue(auditLog, id);
        logs[id] = auditLog;
        return auditLog;
    }

    public AuditLog? GetById(int id) => logs.GetValueOrDefault(id);

    public IReadOnlyList<AuditLog> Find(AuditEntityType entityType, int entityId, DateTime fromUtc, DateTime toUtc) =>
        logs.Values
            .Where(log => log.EntityType == entityType && log.EntityId == entityId)
            .Where(log => log.OccurredAt >= fromUtc && log.OccurredAt < toUtc)
            .OrderByDescending(log => log.OccurredAt)
            .ThenBy(log => log.Id)
            .ToList();
}
