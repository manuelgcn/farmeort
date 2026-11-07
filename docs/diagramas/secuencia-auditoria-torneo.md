# Secuencia de cancelación auditada de un torneo

Esta secuencia describe el flujo de OD2-113-B para trasladarlo a Astah. Quedan pendientes `secuencia-auditoria-torneo.asta`, su exportación PNG y la actualización de la fuente y exportación del diagrama de clases de OD2-151. El entorno de revisión de 113-C carece de Astah.

```mermaid
sequenceDiagram
    actor A as Administrador
    participant F as Filtros de autenticación y autorización
    participant C as TournamentsController
    participant S as TournamentService
    participant T as TransactionRunner
    participant R as TournamentRepository
    participant L as AuditLogger
    participant AR as AuditLogRepository
    participant DB as FarmeORTContext / base relacional

    A->>F: PATCH /api/v1/tournaments/{id} con Cancelled
    F->>C: User autenticado en AuthenticatedUserContext
    C->>S: SetStatus(id, Cancelled, actor)
    S->>R: GetById(id) con agregado y token
    R-->>S: Torneo y versión leída
    S->>T: Execute(operación)
    T->>DB: BEGIN
    T->>S: Ejecutar delegado
    opt Validación y guardado de negocio exitosos
        S->>S: Capturar estado anterior y cancelar agregado
        S->>R: Update(torneo)
        R->>DB: SaveChanges con token original
        DB-->>R: Guardado de negocio dentro de la transacción
        S->>L: Record(Tournament, id, transición, actor)
        L->>L: Comprobar transacción y copiar ID, nickname y UTC
        L->>AR: Add(AuditLog)
        AR->>DB: SaveChanges de auditoría
    end
    alt El delegado retorna y el commit se confirma
        S-->>T: Torneo actualizado
        T->>DB: COMMIT
        T-->>S: Resultado confirmado
        S-->>C: Torneo actualizado
        C-->>A: HTTP 200
    else Falla el delegado o el commit
        Note over S,T: La excepción interrumpe los pasos siguientes
        T->>DB: Intentar rollback y limpiar ChangeTracker
        T-->>S: Propagar la excepción original
        S-->>C: Excepción
        C-->>A: Respuesta del filtro de errores
    end
```

El servicio comprueba el rol antes de cargar el torneo. Una cancelación válida muta estado, inscripciones aceptadas y batallas sin resolver dentro del delegado. Ambos repositorios guardan en el mismo contexto Scoped. El éxito se devuelve después del commit.

Una validación fallida interrumpe el flujo en el paso que la detecta. Un token obsoleto se traduce a `ConcurrentModificationException` y HTTP 409. Un fallo de auditoría de infraestructura después del guardado de negocio revierte la operación y el filtro devuelve HTTP 500. El ejecutor conserva la excepción principal al intentar limpiar y liberar la transacción.

La prueba SQLite compara el agregado completo desde otro contexto. La comprobación SQL Server de 113-C fuerza el rechazo de la auditoría solo cuando ya se ven la cancelación y sus efectos dentro de la transacción. [Matriz y evidencia](../especificacion-api.md#317-registro-de-auditoría).
