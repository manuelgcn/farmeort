using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class AuditLogService(IAuditLogRepository repository, TimeProvider clock) : IAuditLogService
{
    public IReadOnlyList<AuditLog> Find(AuditEntityType entityType, int entityId, DateTime from, DateTime to) =>
        repository.Find(entityType, entityId, from, to);
}
