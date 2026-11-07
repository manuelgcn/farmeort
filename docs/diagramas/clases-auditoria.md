# Auditoría: contrato y diagrama de clases (OD2-112)

Este documento explica el mecanismo implementado. La fuente editable del diagrama es [`clases-auditoria.asta`](clases-auditoria.asta), y la imagen es su exportación desde Astah.

![Clases del mecanismo de auditoría](clases-auditoria.png)

El diagrama de OD2-151 muestra el mecanismo. Su nota sobre servicios aún sin integrar quedó desfasada después de OD2-105 y OD2-113. La tabla de consumidores de abajo documenta las relaciones vigentes y los cambios a trasladar a Astah. La fuente y la exportación de OD2-151 conservan su corte original. [Secuencia de importación](secuencia-importar-skills.png).

Las operaciones de las implementaciones se muestran en sus interfaces para evitar repetir las mismas firmas. Se omiten los miembros de `FarmeORTContext` ajenos a la auditoría. Las flechas de uso no representan relaciones ni claves foráneas entre tablas.

## Capas y configuración

| Capa | Componentes |
|---|---|
| Domain | `AuditLog`, `AuditEntityType`, `User` como entrada del logger |
| IBusinessLogic / BusinessLogic | `IAuditLogger` / `AuditLogger` |
| IDataAccess / DataAccess | `IAuditLogRepository`, `ITransactionRunner` / `AuditLogRepository`, `TransactionRunner`, `FarmeORTContext` |
| WebApi | `Program.cs` registra las implementaciones y los controllers pasan el usuario autenticado a los servicios |

`Program.cs` registra logger, repositorio y ejecutor como Scoped, junto con el contexto. `TimeProvider.System` es Singleton. El ejecutor recibe también `ILogger<TransactionRunner>` de la infraestructura de logging. Las interfaces de negocio y de transacciones no exponen tipos de EF.

## Consumidores vigentes

| Origen | Dependencia | Uso |
|---|---|---|
| `SkillsController` | `ISkillService` | Pasa el Administrador autenticado para altas, ediciones y cambios de actividad. |
| `SkillImportService` | `ISkillService` | Usa el mismo camino de alta por valores con el actor y el nombre del importador. |
| `TournamentsController` | `ITournamentService` | Pasa el actor autenticado para altas, ediciones, cancelaciones y finalizaciones. |
| `RoundsController` | `IRoundService` | Pasa el Organizador autenticado y el servicio comprueba la propiedad por ID. |
| `SkillService`, `TournamentService`, `RoundService` | `ITransactionRunner`, `IAuditLogger` | El servicio coordina el guardado y registra un evento cuando corresponde. |
| Repositorios EF de negocio, `AuditLogRepository`, `TransactionRunner` | `FarmeORTContext` | Comparten el contexto Scoped y la transacción abierta por el ejecutor. |

Al actualizar el archivo Astah, agregar estas dependencias y sustituir la nota de integración. Las dependencias internas del mecanismo siguen representadas por el diagrama de OD2-151. [Flujo de cancelación para trasladar a Astah](secuencia-auditoria-torneo.md).

## Uso del mecanismo

La secuencia pertenece al camino dueño de la operación. Un caller de ese camino no debe abrir otra transacción alrededor de la llamada.

1. Entrar en `Execute` con el contexto sin cambios pendientes, antes de mutar o guardar entidades.
2. Ejecutar y guardar el cambio mediante los repositorios del mismo scope/contexto.
3. Llamar a `Record` con el `User` autenticado. El logger rechaza nulo con ValidationException, copia inmediatamente Id y Nickname y usa esos valores históricos; no guarda la referencia al User. El dominio exige un id humano positivo. El logger genera una marca UTC y reutiliza la validación del dominio.
4. Terminar el trabajo dentro del delegado y devolver un resultado síncrono materializado. El ejecutor confirma la transacción al retornar el delegado.

Los `SaveChanges()` inmediatos de los repositorios participan en esa transacción relacional. El logger comprueba que haya una transacción activa; no abre ni confirma una propia. `AuditLogRepository.Add` es una pieza de persistencia inferior que guarda inmediatamente: los casos de uso deben pasar por el logger y compartir el límite transaccional.

Las excepciones deben salir del delegado: si el llamador absorbe un fallo y retorna éxito, el ejecutor confirma. Si la operación o el commit fallan, el ejecutor intenta rollback, limpieza del ChangeTracker y disposal por separado; conserva la excepción principal y su stack, aun si falla el registro de errores secundarios. Tras un fallo se descartan las entidades de la operación; si falla la limpieza, se descarta todo el scope. Una excepción de disposal después de un commit exitoso se propaga con los datos ya confirmados. Un fallo de comunicación durante el commit puede dejar un resultado desconocido: el contrato no ofrece reintentos automáticos ni idempotencia.

No se admiten transacciones anidadas ni cambios pendientes al entrar. Se rechazan resultados declarados `Task`, `ValueTask` y sus variantes soportadas antes de ejecutar el delegado. No se detectan tareas ocultas como `object`, awaitables personalizados, enumerables diferidos ni efectos externos. No hay contrato asíncrono ni uso concurrente del mismo scope.

## Convención de composición para OD2-113, OD2-105 y OD2-109

La creación manual y la importada comparten un camino en `SkillService`. El servicio abre `Execute` por skill antes de construir la entidad, la guarda, registra la auditoría y confirma ambos cambios. El importador delega la creación de cada ítem a ese camino.

El contrato de entrada transporta los siguientes datos.

| Dato | Convención |
|---|---|
| Valores de alta | Code, Name, Description, Category y Difficulty como datos de entrada de la capa de negocio, todavía sin aplicarlos a una entidad seguida. La construcción/validación de Skill ocurre dentro del camino compartido. No se pasa SkillRequest de WebApi a BusinessLogic. |
| Responsable | El mismo `User` autenticado para la acción manual o cada ítem importado. Es obligatorio y su identidad debe ser válida; no se envían id y apodo independientes. |
| Metadatos del importador | Nombre opcional: ausente en el alta manual, presente y no vacío en la importación. Lo obtiene el servidor del `ISkillImporter.Name` seleccionado, no del JSON del cliente. El nombre integra la descripción del único registro, sin agregar columnas. |

OD2-105 implementó `ISkillService.Create(SkillCreation creation, User responsibleUser, string? importerName)`. OD2-113 conectó el alta manual con `importerName` ausente y retiró `Create(Skill)`. El único `Record` del camino compartido incorpora el nombre real del importador cuando corresponde.

El error de validación o guardado debe salir del delegado y de `Execute`. Solo después de la reversión y limpieza el importador puede capturar el rechazo de ese ítem, informar su motivo y continuar con el siguiente. No se captura el error dentro del delegado para devolver éxito. Si no puede asegurarse el resultado por un fallo de infraestructura, commit o limpieza, se interrumpe el procesamiento y se descarta el scope; no se continúa ni reintenta ciegamente.

La edición y las transiciones de OD2-113 siguen el mismo límite transaccional. La [matriz de operaciones](../especificacion-api.md#317-registro-de-auditoría) delimita eventos implementados y decisiones pendientes. OD2-109 es dueño de suspensión y reanudación.

## Persistencia e integración pendiente

`AuditLogs` conserva siete campos, todos obligatorios, sin FK a Users ni a las entidades auditadas. ResponsibleUserId es int NOT NULL y el dominio exige que sea positivo; no hay un responsable de sistema ni un id inventado para suplir al humano. El enum se guarda mediante sus nombres `Skill` y `Tournament`; renombrarlos requiere tratar los datos existentes. `OccurredAt` se almacena como `datetime2` en UTC y el conversor restaura `DateTimeKind.Utc` al leer. La conversión horaria de consultas queda en OD2-114.

La corrección 3 de la review sustituye el soporte de sistema anterior: se retiraron RecordSystem, ForSystem y el constructor nullable. La evidencia de aquella versión permanece como historia en la bitácora. Se ajustó AddAuditLogs sin cambiar el identificador 20261105010633_AddAuditLogs: una base que ya lo tenga en su historial no recibirá automáticamente el cambio de nulabilidad al ejecutar database update. Antes de actualizar una instalación anterior se debe revisar su esquema/datos y aprobar un cambio de esquema hacia adelante; no se debe revertir y recrear AuditLogs perdiendo registros. El procedimiento de evaluación sin ejecución está en la bitácora de esta corrección.

Los controllers de OD2-105 y OD2-113 obtienen el `User` autenticado de `HttpContext.Items[AuthenticatedUserContext.UserKey]`. Los servicios pasan ese actor al logger, que guarda su ID y nickname históricos. `OrganizerId` identifica al organizador asignado al torneo y conserva su propósito de negocio.

La evolución y los desvíos del DoD se registran en la [bitácora de OD2-112](../bitacora-de-diseno.md#2026-11-04--cierre-documental-y-contraste-del-dod-od2-112-incremento-4). La [revisión documental](../bitacora-de-diseno.md#od2-112-review-documentacion) distingue la limpieza del texto y la aceptación formal del PR #53. El diagrama en Astah se registra en la [entrada de OD2-151](../bitacora-de-diseno.md#2026-11-05--diagrama-de-clases-de-auditoría-en-astah-od2-151).
