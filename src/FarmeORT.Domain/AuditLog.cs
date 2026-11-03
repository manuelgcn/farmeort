using FarmeORT.Exceptions;

namespace FarmeORT.Domain;

public sealed class AuditLog
{
    public AuditLog(DateTime occurredAt, AuditEntityType entityType, int entityId, string description, int responsibleUserId, string responsibleUser)
        : this(occurredAt, entityType, entityId, description, responsibleUser, responsibleUserId)
    {
    }

    private AuditLog(DateTime occurredAt, AuditEntityType entityType, int entityId, string description, string responsibleUser, int? responsibleUserId)
    {
        if (occurredAt.Kind != DateTimeKind.Utc)
        {
            throw new ValidationException("La fecha y hora de auditoría debe estar en UTC.");
        }

        if (entityId <= 0)
        {
            throw new ValidationException("El identificador de la entidad auditada debe ser positivo.");
        }

        if (!Enum.IsDefined(entityType))
        {
            throw new ValidationException("El tipo de entidad auditada no es válido.");
        }

        if (responsibleUserId is <= 0)
        {
            throw new ValidationException("El identificador del usuario responsable debe ser positivo.");
        }

        OccurredAt = occurredAt;
        EntityType = entityType;
        EntityId = entityId;
        Description = TrimmedRequiredText(description, "la descripción");
        ResponsibleUserId = responsibleUserId;
        ResponsibleUser = TrimmedRequiredText(responsibleUser,
            responsibleUserId.HasValue ? "el usuario responsable" : "el origen del evento del sistema");
    }

    public static AuditLog ForSystem(DateTime occurredAt, AuditEntityType entityType, int entityId, string description, string systemSource) =>
        new(occurredAt, entityType, entityId, description, systemSource, responsibleUserId: null);

    public int Id { get; private set; }

    public DateTime OccurredAt { get; private set; }

    public AuditEntityType EntityType { get; private set; }

    public int EntityId { get; private set; }

    public string Description { get; private set; }

    public int? ResponsibleUserId { get; private set; }

    public string ResponsibleUser { get; private set; }

    private static string TrimmedRequiredText(string value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ValidationException($"Falta {field} en el registro de auditoría.");
        }

        return value.Trim();
    }
}