using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IAuditLogger
{
    // Se invoca dentro de ITransactionRunner.Execute, después del guardado de negocio.
    // Recibe el usuario autenticado y copia Id/Nickname; no conserva una referencia al User.
    AuditLog Record(AuditEntityType entityType, int entityId, string description, User responsibleUser);

    AuditLog RecordSystem(AuditEntityType entityType, int entityId, string description, string systemSource);
}