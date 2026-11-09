using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface IAuditLogRepository
{
    AuditLog Add(AuditLog auditLog);

    AuditLog? GetById(int id);

    IReadOnlyList<AuditLog> Find(AuditEntityType entityType, int entityId, DateTime fromUtc, DateTime toUtc);
}
