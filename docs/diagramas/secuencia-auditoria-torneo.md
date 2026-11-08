# Secuencia de modificación auditada de obligatorias

Guion exacto para producir el diagrama en Astah. **Pendiente:** `docs/diagramas/secuencia-auditoria-torneo.asta` y su exportación `docs/diagramas/secuencia-auditoria-torneo.png`. Astah no está disponible en el entorno de esta corrección de PR #57; este Markdown no sustituye la fuente `.asta` ni acredita el DoD. El diagrama de clases existente también requiere los [cambios indicados](clases-auditoria.md#cambios-de-clases-requeridos-por-la-review-de-pr-57-07112026).

## Participantes y disposición

De izquierda a derecha: actor «Organizador dueño», «Filtros de autenticación/autorización», `TournamentsController`, `SetMandatorySkillsRequest`, `TournamentService`, `TransactionRunner : ITransactionRunner`, «Repositorios de consulta» (`ITournamentRepository`, `ISkillRepository`, `IPlayerSkillRepository`), `Tournament`, `TournamentRepository`, `AuditLogger : IAuditLogger`, `AuditLogRepository`, `FarmeORTContext / SQL relacional`, «Filtro de excepciones».

Usar activaciones para Controller, Service, Execute y Record. Las llamadas son síncronas; respuestas discontinuas. Delimitar BEGIN–COMMIT/ROLLBACK como una única transacción del contexto Scoped. El actor de Record es el mismo User autenticado, no un dato del JSON.

## Mensajes y fragmentos UML

1. Actor → Filtros: `PUT /api/v1/tournaments/{id}/mandatory-skills {skillIds:[newId]}`. Autenticar y exigir rol Organizer. Filtros → Controller: continuar con User en `AuthenticatedUserContext.UserKey`. Rama de rechazo: 401/403 sin llamada al servicio ni Record.
2. Controller → Request: `ToSkillIds()`; retorna la lista. Un fallo de request va al filtro de excepciones (400); no inicia transacción.
3. Controller → Service: `SetMandatorySkills(id, skillIds, CurrentUser)`.
4. Service → Runner: `Execute(delegado)`. Runner comprueba no anidamiento ni cambios pendientes; Runner → Contexto: `BeginTransaction()`; Contexto → SQL: `BEGIN`. Runner → Service: ejecutar delegado.
5. Service → Repositorios de consulta: `GetById(id)`; devuelve agregado con su token de concurrencia. Service → Tournament: `EnsureOrganizedBy(organizer.Id)`, `EnsureIsOpen()`. Service → Skills: `GetById` de cada id; comprobar activas. Service → repertorios: comprobar cada inscripción Accepted. Las validaciones de cantidad y duplicados también siguen vigentes al asignar RequiredSkillIds.
6. Service → Service: materializar skills solicitadas; comparar `RequiredSkillIds.ToHashSet().SetEquals(skillIds)`; obtener y materializar códigos anteriores **antes** de reemplazar la lista. Ejemplo `OLD01 → NEW02`, vacío `ninguna`.
7. Service → Tournament: `RequiredSkillIds = skillIds`; Service → TournamentRepository: `Update(tournament)`; Repository → Contexto: `SaveChanges()`; Contexto → SQL: UPDATE con token original. Respuesta: cambio guardado dentro de la transacción, todavía sin commit.
8. Fragmento `opt [conjunto distinto]`: Service → Logger: `Record(Tournament, id, "Se modificaron las skills obligatorias: OLD01 → NEW02.", organizer)`. Logger comprueba `IsActive`, copia ID/nickname y fecha UTC; Logger → AuditRepository: `Add(AuditLog)`; AuditRepository → Contexto: `SaveChanges()`; Contexto → SQL: `INSERT AuditLogs`.
9. Fragmento `alt` con tres caminos:
   - `[validaciones y guardados exitosos]`: Service → Runner: lista materializada de skills; Runner → SQL: `COMMIT`; Runner → Service → Controller: resultado confirmado; Controller → Actor: HTTP 200 con skills. Si la solicitud era idéntica o solo reordenaba, se omitió Record, conservando respuesta/orden y guardado vigentes.
   - `[falla INSERT AuditLogs después del UPDATE]`: SQL devuelve error de inserción; la excepción atraviesa repositorio, logger y delegado; Runner → SQL: `ROLLBACK`; Runner → Contexto: `ChangeTracker.Clear()`; liberar transacción, propagar excepción original; filtro → Actor: HTTP 500. Nota: «Otro contexto observa las obligatorias anteriores y ningún evento nuevo».
   - `[rechazo de negocio o conflicto de concurrencia]`: interrumpir los mensajes siguientes, sin Record; Runner intenta rollback, limpia y libera; filtro traduce la excepción existente (400/403/404/409 según causa; token obsoleto: 409 ConcurrentModification). No inventar una respuesta exitosa.
10. Nota al Runner: ante fallo de commit también intenta rollback/limpieza; conserva la excepción principal. Un fallo de comunicación en commit puede dejar resultado desconocido: sin promesa de reintento automático. Dispose falla tras commit: los datos ya pueden estar confirmados.

## Producción y comprobación pendientes

Crear un proyecto Astah con diagrama «Modificar obligatorias con auditoría», dibujar participantes/mensajes y fragmentos anteriores, guardar exactamente `docs/diagramas/secuencia-auditoria-torneo.asta` y exportar `docs/diagramas/secuencia-auditoria-torneo.png`. Reabrir la fuente y verificar que todos los caminos están editables y que el PNG completo permite leer actor, validaciones, transacción, guardado, Record, commit y rollback. No dibujar el fallo como un camino que continúa hasta commit.

Las pruebas actuales comprueban el flujo HTTP con WebApplicationFactory y la atomicidad con SQLite usando el runner real. La evidencia histórica de 113-C sobre cancelación y skills permanece en la bitácora; no prueba por sí sola el nuevo caso de obligatorias. [Matriz y verificaciones](../especificacion-api.md#317-registro-de-auditoría).
