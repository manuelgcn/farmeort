# Auditoría: clases y límite transaccional (OD2-112)

Diagrama del mecanismo implementado en OD2-112, incluidas sus correcciones de review. Complementa los modelos generales de Astah; no los sustituye ni modifica.

Las relaciones dibujadas están implementadas. `SkillService` y `TournamentService` existen, pero se muestran sin relaciones de auditoría: todavía no reciben ni llaman al logger o al ejecutor. Esa integración corresponde a OD2-113.

```mermaid
classDiagram
    direction TB

    class AuditLog {
        <<sealed>>
        +int Id
        +DateTime OccurredAt
        +AuditEntityType EntityType
        +int EntityId
        +string Description
        +int? ResponsibleUserId
        +string ResponsibleUser
        +AuditLog(DateTime occurredAt, AuditEntityType entityType, int entityId, string description, int responsibleUserId, string responsibleUser)
        +ForSystem(DateTime occurredAt, AuditEntityType entityType, int entityId, string description, string systemSource) AuditLog$
    }

    class AuditEntityType {
        <<enumeration>>
        Skill
        Tournament
    }

    class User {
        <<sealed>>
        +int Id
        +string Nickname
    }

    class IAuditLogRepository {
        <<interface>>
        +Add(AuditLog auditLog) AuditLog
        +GetById(int id) AuditLog?
    }
    class AuditLogRepository {
        <<sealed>>
    }

    class IAuditLogger {
        <<interface>>
        +Record(AuditEntityType entityType, int entityId, string description, User responsibleUser) AuditLog
        +RecordSystem(AuditEntityType entityType, int entityId, string description, string systemSource) AuditLog
    }
    class AuditLogger {
        <<sealed>>
    }

    class ITransactionRunner {
        <<interface>>
        +bool IsActive
        +Execute~T~(Func~T~ operation) T
    }
    class TransactionRunner {
        <<sealed>>
    }

    class FarmeORTContext {
        <<sealed>>
        +DbSet~AuditLog~ AuditLogs
        +SaveChanges(bool acceptAllChangesOnSuccess) int
        +SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken) Task~int~
    }
    class DbContext {
        <<EFCore>>
    }
    class TimeProvider {
        <<DotNet>>
        +GetUtcNow() DateTimeOffset
    }
    class SkillService {
        <<SinIntegracionDeAuditoria>>
    }
    class TournamentService {
        <<SinIntegracionDeAuditoria>>
    }

    IAuditLogRepository <|.. AuditLogRepository
    IAuditLogger <|.. AuditLogger
    ITransactionRunner <|.. TransactionRunner
    DbContext <|-- FarmeORTContext

    AuditLog --> AuditEntityType : tipo validado
    AuditLogger --> IAuditLogRepository : guarda
    AuditLogger --> ITransactionRunner : comprueba IsActive
    AuditLogger --> TimeProvider : obtiene UTC
    AuditLogger ..> AuditLog : construye y valida
    AuditLogger ..> User : recibe y copia identidad
    AuditLogRepository --> FarmeORTContext : contexto Scoped compartido
    AuditLogRepository ..> AuditLog : agrega y recupera
    TransactionRunner --> FarmeORTContext : transaccion y seguimiento
    FarmeORTContext ..> AuditLog : mapea AuditLogs

    note for AuditLog "Propiedades de lectura publica con setters privados. Actor humano: id positivo y apodo historico. Sistema: id nulo y origen explicito."
    note for TransactionRunner "Execute es sincrono. ILogger de TransactionRunner registra fallos secundarios de limpieza."
```

Las operaciones de las implementaciones se muestran en sus interfaces para evitar repetir las mismas firmas. Se omiten miembros ajenos a la auditoría de `FarmeORTContext` y de los servicios existentes. Las flechas de uso no representan relaciones ni claves foráneas entre tablas.

## Capas y configuración

| Capa | Componentes |
|---|---|
| Domain | `AuditLog`, `AuditEntityType` |
| IBusinessLogic / BusinessLogic | `IAuditLogger` / `AuditLogger` |
| IDataAccess / DataAccess | `IAuditLogRepository`, `ITransactionRunner` / `AuditLogRepository`, `TransactionRunner`, `FarmeORTContext` |
| WebApi | `Program.cs` registra las implementaciones; los controllers todavía no las usan |

`Program.cs` registra logger, repositorio y ejecutor como Scoped, junto con el contexto. `TimeProvider.System` es Singleton. El ejecutor recibe también `ILogger<TransactionRunner>` de la infraestructura de logging. Las interfaces de negocio y de transacciones no exponen tipos de EF.

## Uso que deberán respetar los futuros consumidores

1. Entrar en `Execute` con el contexto sin cambios pendientes, antes de mutar o guardar entidades.
2. Ejecutar y guardar el cambio mediante los repositorios del mismo scope/contexto.
3. Llamar a `Record` con id y apodo histórico del actor humano, o a `RecordSystem` con un origen explícito. El logger genera una marca UTC y reutiliza la validación del dominio.
4. Terminar el trabajo dentro del delegado y devolver un resultado síncrono materializado. El ejecutor confirma la transacción al retornar el delegado.

Los `SaveChanges()` inmediatos de los repositorios participan en esa transacción relacional. El logger comprueba que haya una transacción activa; no abre ni confirma una propia. `AuditLogRepository.Add` es una pieza de persistencia inferior que guarda inmediatamente: los casos de uso deben pasar por el logger y compartir el límite transaccional.

Las excepciones deben salir del delegado: si el llamador absorbe un fallo y retorna éxito, el ejecutor confirma. Si la operación o el commit fallan, el ejecutor intenta rollback, limpieza del ChangeTracker y disposal por separado; conserva la excepción principal y su stack, aun si falla el registro de errores secundarios. Tras un fallo se descartan las entidades de la operación; si falla la limpieza, se descarta todo el scope. Una excepción de disposal después de un commit exitoso se propaga con los datos ya confirmados. Un fallo de comunicación durante el commit puede dejar un resultado desconocido: el contrato no ofrece reintentos automáticos ni idempotencia.

No se admiten transacciones anidadas ni cambios pendientes al entrar. Se rechazan resultados declarados `Task`, `ValueTask` y sus variantes soportadas antes de ejecutar el delegado. No se detectan tareas ocultas como `object`, awaitables personalizados, enumerables diferidos ni efectos externos. No hay contrato asíncrono ni uso concurrente del mismo scope.

## Persistencia e integración pendiente

`AuditLogs` conserva siete campos, sin FK a Users ni a las entidades auditadas. El enum se guarda mediante sus nombres `Skill` y `Tournament`; renombrarlos requiere tratar los datos existentes. `OccurredAt` se almacena como `datetime2` en UTC y el conversor restaura `DateTimeKind.Utc` al leer. La conversión horaria de consultas queda en OD2-114.

OD2-113 deberá obtener el actor autenticado y pasarlo al caso de uso y al logger; no debe confiar en un actor enviado en el cuerpo del request ni confundirlo con el organizador asignado. La autenticación actual coloca el usuario en `HttpContext.Items[AuthenticatedUserContext.UserKey]`. Esta es una pauta de integración pendiente: OD2-112 no propaga ese usuario ni cambia firmas de servicios. Importación y suspensión deberán usar el mecanismo desde sus propios tickets.

La evidencia y los desvíos del DoD se registran en la [bitácora de OD2-112](../bitacora-de-diseno.md#2026-11-04--cierre-documental-y-contraste-del-dod-od2-112-incremento-4).
