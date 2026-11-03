using FarmeORT.Domain;

namespace FarmeORT.IDataAccess;

public interface IAuditLogRepository
{
    AuditLog Add(AuditLog auditLog);

    AuditLog? GetById(int id);
}