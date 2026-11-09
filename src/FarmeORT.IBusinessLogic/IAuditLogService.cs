using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IAuditLogService
{
    IReadOnlyList<AuditLog> Find(AuditEntityType entityType, int entityId, DateTime from, DateTime to);
}
