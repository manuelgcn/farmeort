using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class AuditLogService(IAuditLogRepository repository, TimeProvider clock) : IAuditLogService
{
    public IReadOnlyList<AuditLog> Find(AuditEntityType entityType, int entityId, DateTime from, DateTime to)
    {
        var zone = clock.LocalTimeZone;
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(from, zone);
        var toUtc = TimeZoneInfo.ConvertTimeToUtc(to, zone);
        return repository.Find(entityType, entityId, fromUtc, toUtc);
    }
}
