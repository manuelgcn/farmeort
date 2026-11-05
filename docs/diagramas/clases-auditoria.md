# Auditoría: contrato y borrador de clases (OD2-112)

Este documento explica el mecanismo implementado y conserva un borrador de referencia. La regla documental exige una fuente editable en Astah y su PNG exportado desde esa aplicación.

## Estado del entregable Astah

| Archivo requerido | Estado |
|---|---|
| `clases-auditoria.asta` | Pendiente de creación y apertura real en Astah. |
| `clases-auditoria.png` | Pendiente de exportación desde la fuente Astah y verificación visual. |

Estos archivos todavía no existen. El borrador Mermaid no acredita el requisito `.asta`/`.png`, y no se presenta una imagen generada por otro medio como exportación de Astah. Al completar la fuente nativa, este documento deberá enlazarla y mostrar su PNG; se retirará el bloque Mermaid para mantener una única fuente editable del diagrama. Los diagramas generales existentes se conservan.

## Borrador de referencia

Las relaciones del borrador corresponden al código. `SkillService` y `TournamentService` existen, pero se muestran sin relaciones de auditoría: todavía no reciben ni llaman al logger o al ejecutor. Esa integración corresponde a OD2-113. El borrador no tiene validación visual de un export Astah.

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
        +int ResponsibleUserId
        +string ResponsibleUser
        +AuditLog(DateTime occurredAt, AuditEntityType entityType, int entityId, string description, int responsibleUserId, string responsibleUser)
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

    note for AuditLog "Propiedades de lectura publica con setters privados. Responsable humano obligatorio: id positivo y apodo historico. Sin referencia a User."
    note for TransactionRunner "Execute es sincrono. ILogger de TransactionRunner registra fallos secundarios de limpieza."
```

Las operaciones de las implementaciones se muestran en sus interfaces para evitar repetir las mismas firmas. Se omiten miembros ajenos a la auditoría de `FarmeORTContext` y de los servicios existentes. Las flechas de uso no representan relaciones ni claves foráneas entre tablas.

## Capas y configuración

| Capa | Componentes |
|---|---|
| Domain | `AuditLog`, `AuditEntityType`, `User` como entrada del logger |
| IBusinessLogic / BusinessLogic | `IAuditLogger` / `AuditLogger` |
| IDataAccess / DataAccess | `IAuditLogRepository`, `ITransactionRunner` / `AuditLogRepository`, `TransactionRunner`, `FarmeORTContext` |
| WebApi | `Program.cs` registra las implementaciones; los controllers todavía no las usan |

`Program.cs` registra logger, repositorio y ejecutor como Scoped, junto con el contexto. `TimeProvider.System` es Singleton. El ejecutor recibe también `ILogger<TransactionRunner>` de la infraestructura de logging. Las interfaces de negocio y de transacciones no exponen tipos de EF.

## Uso que deberán respetar los futuros consumidores

La secuencia pertenece al camino dueño de la operación. Un caller de ese camino no debe abrir otra transacción alrededor de la llamada.

1. Entrar en `Execute` con el contexto sin cambios pendientes, antes de mutar o guardar entidades.
2. Ejecutar y guardar el cambio mediante los repositorios del mismo scope/contexto.
3. Llamar a `Record` con el `User` autenticado. El logger rechaza nulo con ValidationException, copia inmediatamente Id y Nickname y usa esos valores históricos; no guarda la referencia al User. El dominio exige un id humano positivo. El logger genera una marca UTC y reutiliza la validación del dominio.
4. Terminar el trabajo dentro del delegado y devolver un resultado síncrono materializado. El ejecutor confirma la transacción al retornar el delegado.

Los `SaveChanges()` inmediatos de los repositorios participan en esa transacción relacional. El logger comprueba que haya una transacción activa; no abre ni confirma una propia. `AuditLogRepository.Add` es una pieza de persistencia inferior que guarda inmediatamente: los casos de uso deben pasar por el logger y compartir el límite transaccional.

Las excepciones deben salir del delegado: si el llamador absorbe un fallo y retorna éxito, el ejecutor confirma. Si la operación o el commit fallan, el ejecutor intenta rollback, limpieza del ChangeTracker y disposal por separado; conserva la excepción principal y su stack, aun si falla el registro de errores secundarios. Tras un fallo se descartan las entidades de la operación; si falla la limpieza, se descarta todo el scope. Una excepción de disposal después de un commit exitoso se propaga con los datos ya confirmados. Un fallo de comunicación durante el commit puede dejar un resultado desconocido: el contrato no ofrece reintentos automáticos ni idempotencia.

No se admiten transacciones anidadas ni cambios pendientes al entrar. Se rechazan resultados declarados `Task`, `ValueTask` y sus variantes soportadas antes de ejecutar el delegado. No se detectan tareas ocultas como `object`, awaitables personalizados, enumerables diferidos ni efectos externos. No hay contrato asíncrono ni uso concurrente del mismo scope.

## Convención de composición para OD2-113, OD2-105 y OD2-109

La creación manual y la importada usarán un único camino de creación de Skill, implementado por el servicio de creación compartido. Ese camino será dueño de `Execute` por skill: lo abrirá antes de construir o mutar la entidad, guardará la skill, generará exactamente un registro y confirmará ambos juntos. El importador no abrirá otro `Execute` alrededor del lote ni de la llamada de creación, ni agregará un segundo registro por su cuenta.

El contrato futuro de entrada deberá transportar:

| Dato | Convención |
|---|---|
| Valores de alta | Code, Name, Description, Category y Difficulty como datos de entrada de la capa de negocio, todavía sin aplicarlos a una entidad seguida. La construcción/validación de Skill ocurre dentro del camino compartido. No se pasa SkillRequest de WebApi a BusinessLogic. |
| Responsable | El mismo `User` autenticado para la acción manual o cada ítem importado. Es obligatorio y su identidad debe ser válida; no se envían id y apodo independientes. |
| Metadatos del importador | Nombre opcional: ausente en el alta manual, presente y no vacío en la importación. Lo obtiene el servidor del `ISkillImporter.Name` seleccionado, no del JSON del cliente. El nombre integra la descripción del único registro, sin agregar columnas. |

Como esquema de firma futuro, no implementado, `Create(SkillCreation input, User responsibleUser, string? importerName)` expresa esos datos; SkillCreation sería un comando de entrada de negocio con los cinco valores de alta. Hoy no existe ese comando: `ISkillService.Create(Skill)` y sus callers productivos permanecen sin cambios. Los tickets consumidores deberán adaptar ese contrato y probar el camino único; este documento no introduce otro servicio, interfaz o DTO productivo.

OD2-113 conectará el alta manual a ese camino con importerName ausente. OD2-105 invocará el mismo camino por cada elemento, pasando User y el nombre real del importador, sin envolverlo en otra transacción. La descripción distinguirá el alta manual de la importada y contendrá el importador cuando corresponda; habrá un solo `Record` en el camino de creación, no otro en el bucle de importación.

El error de validación o guardado debe salir del delegado y de `Execute`. Solo después de la reversión y limpieza el importador puede capturar el rechazo de ese ítem, informar su motivo y continuar con el siguiente. No se captura el error dentro del delegado para devolver éxito. Si no puede asegurarse el resultado por un fallo de infraestructura, commit o limpieza, se interrumpe el procesamiento y se descarta el scope; no se continúa ni reintenta ciegamente.

Para modificación, cambios de estado y suspensión/reanudación, el caso de uso dueño abre un único `Execute` antes de mutar, guarda y llama al logger una vez por el cambio que le corresponde. Los métodos internos que ese caso de uso utilice no vuelven a abrirlo. El rechazo actual del runner a transacciones anidadas se conserva. No hay importación ni llamadas auditadas de servicios implementadas en este incremento.

## Persistencia e integración pendiente

`AuditLogs` conserva siete campos, todos obligatorios, sin FK a Users ni a las entidades auditadas. ResponsibleUserId es int NOT NULL y el dominio exige que sea positivo; no hay un responsable de sistema ni un id inventado para suplir al humano. El enum se guarda mediante sus nombres `Skill` y `Tournament`; renombrarlos requiere tratar los datos existentes. `OccurredAt` se almacena como `datetime2` en UTC y el conversor restaura `DateTimeKind.Utc` al leer. La conversión horaria de consultas queda en OD2-114.

La corrección 3 de la review sustituye el soporte de sistema anterior: se retiraron RecordSystem, ForSystem y el constructor nullable. La evidencia de aquella versión permanece como historia en la bitácora. Se ajustó AddAuditLogs sin cambiar el identificador 20261105010633_AddAuditLogs: una base que ya lo tenga en su historial no recibirá automáticamente el cambio de nulabilidad al ejecutar database update. Antes de actualizar una instalación anterior se debe revisar su esquema/datos y aprobar un cambio de esquema hacia adelante; no se debe revertir y recrear AuditLogs perdiendo registros. El procedimiento de evaluación sin ejecución está en la bitácora de esta corrección.

La convención para todos los consumidores es que el controller obtiene el `User` autenticado de `HttpContext.Items[AuthenticatedUserContext.UserKey]` y lo pasa al servicio, que lo entrega al logger. Nunca se toma el responsable del JSON ni se confunde con OrganizerId. El logger implementa ya la entrada User y su copia histórica; la propagación por controllers y servicios sigue pendiente de OD2-113/105/109, sin un ICurrentUser ni acceso a HttpContext dentro del logger. Importación y suspensión usan esta misma convención desde sus propios tickets, sin esperar otra definición del responsable.

La evolución y los desvíos del DoD se registran en la [bitácora de OD2-112](../bitacora-de-diseno.md#2026-11-04--cierre-documental-y-contraste-del-dod-od2-112-incremento-4). La [revisión documental](../bitacora-de-diseno.md#od2-112-review-documentacion) distingue la limpieza del texto, el entregable Astah pendiente y la aceptación formal del PR #53.
