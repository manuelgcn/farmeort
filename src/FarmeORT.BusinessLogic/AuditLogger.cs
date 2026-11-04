using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.BusinessLogic;

public sealed class AuditLogger(IAuditLogRepository repository, TimeProvider clock, ITransactionRunner transactions) : IAuditLogger
{
    public AuditLog Record(AuditEntityType entityType, int entityId, string description, int responsibleUserId, string responsibleUser) =>
        Save(new AuditLog(clock.GetUtcNow().UtcDateTime, entityType, entityId, description, responsibleUserId, responsibleUser));

    public AuditLog RecordSystem(AuditEntityType entityType, int entityId, string description, string systemSource) =>
        Save(AuditLog.ForSystem(clock.GetUtcNow().UtcDateTime, entityType, entityId, description, systemSource));

    private AuditLog Save(AuditLog log)
    {
        if (!transactions.IsActive)
        {
            throw new InvalidOperationException("La auditoría requiere una transacción activa compartida con la operación de negocio.");
        }

        return repository.Add(log);
    }
}