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
        var fromUtc = ToUtc(from, zone, nameof(from));
        var toUtc = ToUtc(to, zone, nameof(to));
        if (fromUtc >= toUtc)
        {
            throw new ValidationException("La fecha 'from' debe ser anterior a la fecha 'to'.");
        }

        return repository.Find(entityType, entityId, fromUtc, toUtc);
    }

    private static DateTime ToUtc(DateTime localTime, TimeZoneInfo zone, string parameter)
    {
        if (localTime.Kind != DateTimeKind.Unspecified)
        {
            throw new ValidationException($"La fecha '{parameter}' debe ser una fecha y hora local sin zona ni desplazamiento.");
        }

        if (zone.IsInvalidTime(localTime))
        {
            throw new ValidationException($"La fecha '{parameter}' no existe en la zona horaria configurada.");
        }

        if (zone.IsAmbiguousTime(localTime))
        {
            throw new ValidationException($"La fecha '{parameter}' es ambigua en la zona horaria configurada.");
        }

        var utcTicks = localTime.Ticks - zone.GetUtcOffset(localTime).Ticks;
        if (utcTicks < DateTime.MinValue.Ticks || utcTicks > DateTime.MaxValue.Ticks)
        {
            throw new ValidationException($"La fecha '{parameter}' queda fuera del rango representable en UTC.");
        }

        return new DateTime(utcTicks, DateTimeKind.Utc);
    }
}
