using FarmeORT.Domain;
using FarmeORT.Exceptions;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class AuditLogService(IAuditLogRepository repository, TimeProvider clock) : IAuditLogService
{
    public IReadOnlyList<AuditLog> Find(AuditEntityType entityType, int entityId, DateTime from, DateTime to)
    {
        if (entityType is not (AuditEntityType.Skill or AuditEntityType.Tournament))
        {
            throw new ValidationException("El filtro 'entityName' debe ser Skill o Tournament.");
        }

        if (entityId <= 0)
        {
            throw new ValidationException("El filtro 'entityId' debe ser un entero positivo.");
        }

        var zone = clock.LocalTimeZone;
        var fromUtc = TimeZoneInfo.ConvertTimeToUtc(from, zone);
        var toUtc = TimeZoneInfo.ConvertTimeToUtc(to, zone);
        return repository.Find(entityType, entityId, fromUtc, toUtc);
    }
}
