# Bitácora de diseño — FarmeORT (Obligatorios 1 y 2 DA2)

Registro de decisiones de diseño e infraestructura con impacto: problema, alternativas consideradas, decisión y justificación, conceptos del curso involucrados, y evidencia. Se indica si la decisión la propuso una IA (Claude Code, Codex u OpenCode) y qué se aceptó o rechazó.

---

## 2026-09-09 — Estructura en capas (assemblies)

**Problema:** la letra exige independencia de librerías: un assembly por paquete lógico, con las implementaciones ocultas detrás de interfaces.

**Alternativas:**
1. Un solo proyecto WebApi con carpetas por capa (Domain/, BusinessLogic/, DataAccess/ como namespaces, no assemblies separados).
2. Un assembly por capa lógica (`Domain`, `IBusinessLogic`/`BusinessLogic`, `IDataAccess`/`DataAccess`, `Models`, `Exceptions`, `WebApi`), con dirección de dependencias fija.

**Decisión y justificación:** opción 2. La WebApi solo referencia interfaces (`IBusinessLogic`, `Models`, `Exceptions`) y agrega `BusinessLogic`/`DataAccess` únicamente para registrarlos en `Program.cs` (DI); nadie referencia a la WebApi. Esto hace explícita la independencia de librerías y facilita testear con Moq sin levantar infraestructura real.

**Conceptos del curso:** inversión de dependencias (DIP), inyección por interfaz, independencia de capas.

**Evidencia:** PR #1 (`feature/solution-skeleton` → `develop`), 12 proyectos en `src/`/`tests/`.

**Propuesto por IA:** sí (Claude Code armó el esqueleto completo).

**Aceptado/Rechazado:** aceptado.

---

## 2026-09-09 — Formato de solución `.slnx` en vez de `.sln`

**Problema:** la guía de la cátedra y los workflows de CI referencian `FarmeORT.sln`, pero el SDK .NET 10 instalado (`10.0.400`) genera por defecto el nuevo formato `.slnx` al correr `dotnet new sln`.

**Alternativas:**
1. Forzar el formato legado con `dotnet new sln -f sln` para no desviarse del texto de la guía.
2. Adoptar `.slnx` (el formato actual que da el SDK) y actualizar toda referencia a `.sln` en workflows, README y comandos.

**Decisión y justificación:** opción 2, por decisión explícita del equipo. La guía quedó desactualizada por una actualización del SDK ocurrida este año; no tiene sentido forzar un formato que el propio SDK considera legado. Se actualizaron `.github/workflows/build-test.yml`, `.github/workflows/code-analysis.yml` y `README.md` para usar `FarmeORT.slnx`.

**Conceptos del curso:** no aplica (decisión de tooling), pero condiciona la reproducibilidad del build en CI para todo el equipo.

**Evidencia:** PR #1, `FarmeORT.slnx`, `.github/workflows/*.yml` con `solution-name: 'FarmeORT.slnx'`.

**Propuesto por IA:** Claude Code propuso inicialmente `-f sln` para alinearse con la guía; el equipo lo corrigió pidiendo mantener `.slnx`.

**Aceptado/Rechazado:** se rechazó la propuesta inicial de la IA (`.sln`); se aceptó `.slnx`.

---

## 2026-09-09 — Actualización de versión del runner self-hosted

**Problema:** el runner Docker de un integrante (`manuelgcn`) aparecía **offline** en GitHub y los checks del PR #1 quedaban en "pending" indefinidamente, pese a que el contenedor logueaba "Listening for Jobs" localmente. Los logs mostraban conflictos repetidos de sesión ("A session for this runner already exists").

**Alternativas:**
1. Reiniciar el contenedor repetidamente esperando que reconecte.
2. Investigar la causa raíz revisando el log completo de registro del runner.

**Decisión y justificación:** se detectó el error real al recrear el contenedor: `ERROR: Your runner version is out of date and can no longer register with GitHub` — GitHub exige desde febrero 2026 una versión mínima de runner (2.329.0) y la imagen tenía pineada la 2.323.0 en `RUNNER_VERSION` (Dockerfile del runner, fuera del repo git). Se actualizó a `2.337.0` (última release de `actions/runner` al momento), se reconstruyó la imagen sin caché (`docker compose build --no-cache`) y se recreó el contenedor. El runner volvió a quedar Idle/Online y tomó los tres jobs correctamente.

**Conceptos del curso:** no aplica a diseño de software, pero es infraestructura de CI/CD compartida por el equipo (pool de runners) — se documenta para que no lo repitan los otros dos integrantes si sus imágenes tienen la misma versión pineada.

**Evidencia:** `255503-302873-308985-self-hosted-runner/Dockerfile` (fuera del repo, nunca se commitea), logs del contenedor `da2-self-hosted-runner`, PR #1 con los tres checks en verde tras el fix.

**Propuesto por IA:** sí, diagnóstico y fix completo por Claude Code.

**Aceptado/Rechazado:** aceptado.

---

## 2026-09-09 — Exclusión de `Program.cs` de la cobertura de código

**Problema:** el check `Test` del workflow reusable exige un mínimo de 90% de cobertura (línea y rama) por assembly. `FarmeORT.WebApi` medía 12.50% de línea porque el bootstrap de `Program.cs` (top-level statements: `WebApplication.CreateBuilder`, `AddControllers`, `MapControllers`, `Run`) no es alcanzable por tests unitarios y solo `HealthController.Get()` estaba cubierto.

**Alternativas:**
1. Escribir un test de integración con `WebApplicationFactory` que levante toda la app solo para subir el número de cobertura.
2. Excluir explícitamente de la medición de cobertura la clase `Program` generada por los top-level statements — patrón estándar en proyectos ASP.NET Core con coverlet.

**Decisión y justificación:** opción 2. Se agregó al final de `Program.cs`:
```csharp
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public partial class Program;
```
Coverlet excluye automáticamente los tipos marcados con `ExcludeFromCodeCoverageAttribute`. Un test de integración solo para inflar el número (opción 1) sería una prueba sin valor real de comportamiento, contrario a "no diseñar para métricas".

**Conceptos del curso:** separación entre código de arranque/infraestructura (no testeable de forma significativa con unit tests) y lógica de negocio testeable.

**Evidencia:** commit `fix: exclude Program.cs bootstrap from code coverage` en PR #1; reporte de cobertura del check `Test` (100% línea y rama en `FarmeORT.WebApi` tras el fix).

**Propuesto por IA:** sí.

**Aceptado/Rechazado:** aceptado.

---

## 2026-09-11 — Modelo de dominio: entidades y relaciones

**Problema:** definir las clases del dominio (`FarmeORT.Domain`) y sus relaciones a partir de la letra, antes de escribir código, para que las reglas de 1.5, 1.8, 1.9 y 2.5 tengan un lugar claro y testeable.

**Alternativas:**
1. Modelo mínimo con `Battle.player1 / player2 / winner / startingPlayer` apuntando a `User`, ronda como `int` en `Battle`, y ELO calculado dentro del servicio que falla la batalla.
2. `BattleParticipant` (2 por batalla) apuntando a `Registration` en vez de a `User`, con `playsFirst`, `isWinner`, `eloBefore`, `eloAfter`; `Round` como entidad; `IEloCalculator` e `IPairingStrategy` como Strategy inyectadas.

**Decisión y justificación:** opción 2.
- Quien participa en una batalla es siempre un inscripto del torneo, así que referenciar la `Registration` es más preciso que referenciar al `User`: eliminar al perdedor es `registration.eliminate()` y el ranking por torneo (2.6) sale de las inscripciones sin joins extra.
- Guardar `eloBefore`/`eloAfter` por participante deja el "ELO ganado o perdido por cada jugador" del detalle 1.7 en su lugar natural, y `isWinner`/`playsFirst` evitan dos referencias más desde `Battle`.
- `Round` como entidad: el detalle del torneo (1.3) devuelve rondas → batallas en una sola llamada y la regla "no generar ronda si la anterior tiene batallas sin resolver" se expresa en `Round.isResolved()`.
- `PlayerSkill` y `Registration` como **clases de asociación** (UML): ambas son relaciones con atributos entre dos entidades, y la notación impone a lo sumo una instancia por par. En `PlayerSkill` eso es literalmente la regla "no declarar dos veces la misma skill". En `Registration` implica que si un jugador cancela y se reinscribe (torneo Open) se reutiliza la misma inscripción (vuelve a Accepted, se actualiza `registeredAt`) en lugar de crear otra; se pierde el historial de cancelaciones, que la letra no pide. En código no cambia nada (entidad con dos FKs e índice único compuesto).
- ELO y emparejamiento como Strategy: 1.10 exige explícitamente que una regla nueva de ELO no modifique el código que finaliza la batalla; 2.5 pide un emparejamiento determinístico y documentado. Ambos quedan como interfaces inyectadas (regla nueva = clase nueva + registro en DI).

**Roles:** rol como enum en `User` vs. herencia `User` ← `Player` / `Organizer` / `Administrator`. La herencia es el modelo más honesto (solo `Player` tiene ELO y repertorio, y `Tournament.organizer : Organizer` hace la regla de rol un tipo), pero si 2.1 permite cambiar el rol de un usuario existente, cambiar de subtipo no lo soportan ni C# ni EF (TPH) sin borrar y recrear la fila. La decisión se cerró con la implementación de 2.1 (entrada del 2026-10-01): el Administrador puede cambiar el rol de un usuario existente, así que se eligió el enum `Role`. Las reglas que la herencia expresaba como tipos se validan en el dominio y en los servicios: el organizador de un torneo debe tener rol Organizador (409 `OrganizerRoleRequired`), y solo el rol Jugador tiene repertorio y se inscribe en torneos.

**Conceptos del curso:** Strategy, OCP/DIP (puntos de extensión inyectados), LSP y herencia vs. composición, agregados y consistencia (Tournament como raíz de inscripciones y rondas).

**Evidencia:** `docs/diagramas/Modelo de Dominio FarmeORT.asta` (diagrama de clases del dominio en Astah, exportado a `Modelo de Dominio FarmeORT.png`); doc `modelo-dominio-uml.md` en el proyecto de Claude. El 2026-10-05 se dejó de mantener la versión PlantUML (`.puml`/`.svg`) y el modelo de Astah se alineó con el código: `User.isDeleted` y `markDeleted()` (baja lógica de 2.1), `Session` sin `createdAt`, `PlayerSkill.level`/`declarationDate`, el campeón del torneo como `User` (no como `Registration`), y las operaciones reales de `Tournament` (`register`, `cancelRegistration`, `ensureIsOpen`, `setDates`, `cancel`). `Round`, `Battle`, `BattleParticipant` y `BattleTurn` quedaron como diseño de 2.5, 1.8 y 1.9 hasta que se implementaron; el 2026-10-07 el modelo se volvió a alinear con el código: `User.passwordHash`, `Registration.registeredAt`, las operaciones reales de `Tournament` (`start`, `addRound`, `getRounds`, `ensureOrganizedBy`, `finish(): void`) y de `Battle` (`cast`, `resolve` con el cálculo de ELO como función, `cancel` interno), `isFull`, `hasUnresolvedBattles` y `currentParticipant` como derivadas, `BattleParticipant.updateElo` sin `isWinner` (el ganador es la asociación `winner` de `Battle`), `BattleTurn` asociado al `User` que lanzó (`player`) en lugar del participante, y las multiplicidades `Round` 1 — `1..*` `Battle` y `Registration` 1 — `0..*` `BattleParticipant`. `Registration` dejó de ser clase de asociación: 1.5 decidió que reinscribirse crea una inscripción nueva (entrada del 2026-10-04), lo que contradice la restricción de "a lo sumo una por par" de esa notación. Ahora es una clase común, parte del agregado del torneo (`Tournament` ◆— `0..*` `Registration`, borrado en cascada) y con su jugador (`Registration` `0..*` → `1` `User`, `player`), como en el código. `PlayerSkill` sigue como clase de asociación, porque ahí la unicidad por par sí es la regla.

**Propuesto por IA:** sí (Claude generó el modelo inicial y el diagrama; la discusión enum vs. herencia la planteó el equipo).

**Aceptado/Rechazado:** aceptadas las opciones de `BattleParticipant → Registration`, `Round` como entidad, clases de asociación para `PlayerSkill`/`Registration` (planteado por el equipo) y Strategy para ELO/emparejamiento. Para los roles se eligió el enum `Role` (ver "Roles").

---

## 2026-09-12 — Registro de jugador: endpoint propio, rol fijo y validaciones en `User`

**Problema:** 1.2 permite que una persona se registre como Jugador sin autenticación. Había que decidir si el registro reutilizaba el mantenimiento administrativo de usuarios, dónde vivirían las validaciones de los datos personales, qué rol y ELO recibiría el nuevo usuario y cómo resolver la unicidad de email y nickname.

**Alternativas:**
1. Reutilizar `POST /users` para todos los tipos de alta, permitiendo que el cliente indique el rol, o exponer un endpoint específico `POST /players` para el autorregistro.
2. Validar nombre, apellido, email, nickname, contraseña y fecha de nacimiento en los DTOs, en el servicio o en la entidad `User`.
3. Recibir `role` y `elo` desde el request, o fijarlos desde la lógica de negocio para el autorregistro.
4. Confiar únicamente en restricciones de base de datos para email y nickname, o comprobar la unicidad explícitamente antes de persistir.

**Decisión y justificación:**
- **Endpoint específico `/players` (1).** El autorregistro tiene reglas distintas del mantenimiento administrativo: es público, siempre crea un Jugador y no permite elegir el rol. Mantenerlo separado de `/users` evita condicionales de autorización y comportamiento según el origen del alta.
- **Validaciones en `User` (2).** Las reglas que determinan si un usuario puede existir pertenecen al dominio y se aplican independientemente de que el alta venga del autorregistro, de un Administrador o de un test. El servicio coordina las comprobaciones que necesitan consultar otros usuarios.
- `Name` no puede quedar vacío; `LastName` debe tener entre 3 y 25 caracteres; el email debe tener formato válido; `Nickname` debe tener entre 3 y 20 caracteres y ser alfanumérico; la contraseña debe cumplir la política definida para usuarios; y la fecha de nacimiento debe corresponder a una persona de al menos 13 años, teniendo en cuenta si ya cumplió años en el año actual.
- **Rol y ELO impuestos por el caso de uso (3).** El autorregistro siempre crea `Role.Player` y comienza con ELO 1200. Ninguno de esos valores se recibe desde el cliente, porque no son decisiones del usuario que se registra.
- **Unicidad explícita (4).** Antes de persistir, el servicio comprueba que no exista otro usuario con el mismo email o nickname. Los conflictos se informan como 409 (`EmailAlreadyInUse` o `NicknameAlreadyInUse`) en lugar de depender de que falle una restricción de infraestructura.
- El controller se limita a traducir el request al dato de entrada correspondiente y delegar en el servicio. La lógica de registro no depende de HTTP ni de EF.
- El alta se considera completa únicamente después de que todas las validaciones y comprobaciones de unicidad pasaron; un rechazo no agrega parcialmente al usuario al repositorio.

**Conceptos del curso:** encapsulamiento e invariantes de dominio, separación de responsabilidades, GRASP Information Expert, inversión de dependencias mediante repositorios, REST (recurso específico según el caso de uso), frontera 400/409 y TDD.

**Evidencia:** rama `feature/player-registration`. `User` concentra las validaciones de los datos del usuario y `UserService.Register` coordina el autorregistro: reutiliza `UserService.Create` forzando `Role.Player`, que inicializa el ELO en 1200 y persiste una única vez si no existen conflictos. `PlayersController` expone `POST /api/v1/players`. Los tests de dominio cubren nombre, apellido, email, nickname, contraseña y mayoría mínima; los tests de negocio verifican rol, ELO, unicidad y persistencia; los tests HTTP verifican el contrato del endpoint y los códigos de error.

**Propuesto por IA:** sí. Ciapessoni desarrolló la funcionalidad con apoyo de Codex para organizar los ciclos TDD, definir los casos límite de las validaciones y separar las reglas del dominio de las comprobaciones de unicidad.

**Aceptado/Rechazado:** aceptado. Se mantuvo un endpoint de autorregistro separado, con rol `Player` y ELO 1200 impuestos por la lógica, validaciones en el dominio y unicidad controlada antes de persistir.

---

## 2026-09-15 — Excepciones de dominio mapeadas a HTTP en un filtro global

**Problema:** los controllers no pueden tener `try/catch` (lo pide la clase y la rúbrica), pero las reglas de negocio tienen que llegar al cliente como el código HTTP correcto y con "el motivo" del rechazo que exigen 1.5, 1.8, 1.9, 2.4 y 2.5. Hace falta un único lugar donde una excepción de dominio se convierta en respuesta HTTP, y ese lugar tiene que existir antes que cualquier otra historia porque todas dependen de él.

**Alternativas:**
1. Cada controller captura sus excepciones y arma la respuesta.
2. Cinco excepciones base (una por código: 400/401/403/404/409) y un `IExceptionFilter` global que las traduce; cualquier otra excepción es 500 genérico.
3. Sobre la 2, dos sub-decisiones: (a) cuerpo de error simplificado `{ "message": "..." }` vs. el contrato completo `{ status, error, message, details }`; (b) código de `error` pasado como parámetro al constructor de la excepción vs. derivado del nombre de la clase.

**Decisión y justificación:** opción 2, con el cuerpo completo y el código derivado del nombre de la clase.

- El filtro global es la única forma de cumplir "sin `try/catch` en controllers" sin duplicar el mapeo en cada uno.
- **Cuerpo completo.** El plan interno del equipo arrancó con `{ "message": "..." }`, pero el capítulo de códigos de retorno del documento de especificación fija el cuerpo único `{ status, error, message, details }`, donde `error` es el código estable que el cliente interpreta por programa. Implementarlo recortado habría obligado a reabrir este PR y todos los tests de error del resto del equipo en cuanto la primera historia necesitara distinguir `TournamentNotOpen` de `AlreadyRegistered`.
- **`error` derivado del nombre de la clase** (`GetType().Name` sin el sufijo `Exception`). Como el `switch` del filtro hace pattern matching por tipo, también matchea subclases: una regla nueva es una subclase de una de las cinco (`TournamentNotOpenException : BusinessRuleException`) y queda mapeada al 409 con `error = "TournamentNotOpen"` sin tocar el filtro. Es el mismo criterio de extensión que la letra exige para `IEloCalculator` en 1.10: regla nueva = clase nueva, código existente cerrado. La alternativa de pasar el código como string al constructor deja el código estable expuesto a typos y no aporta nada a cambio.
- `details` queda en `[]`: el contrato lo marca opcional y hoy ninguna funcionalidad acumula varias validaciones en un mismo request (el patrón acordado es una regla, una excepción, un test). Se agrega la sobrecarga el día que una historia lo necesite, no antes.
- El 500 nunca devuelve `exception.Message` ni stack trace, solo un mensaje genérico fijo.

**Conceptos del curso:** OCP (el filtro queda cerrado a modificación y las excepciones abiertas a extensión), polimorfismo en el pattern matching por tipo, separación de responsabilidades (el controller no sabe de HTTP-de-error), contrato consistente para test-first.

**Evidencia:** PR #2 (`feature/exceptions-http-filter` → `develop`); `src/FarmeORT.Exceptions/*.cs`, `src/FarmeORT.WebApi/Filters/ExceptionFilter.cs`, `src/FarmeORT.Models/ErrorResponse.cs`; 6 tests en `tests/FarmeORT.WebApi.Tests/Filters/ExceptionFilterTests.cs`, uno por código más el 500 (que además verifica que no se filtre el mensaje original).

**Propuesto por IA:** sí (Claude detectó la contradicción entre el cuerpo simplificado del plan interno y el contrato del documento de especificación, y propuso derivar el código del nombre de la clase).

**Aceptado/Rechazado:** aceptado; el equipo eligió explícitamente el contrato completo por sobre el cuerpo simplificado del plan interno.

---

## 2026-09-17 — Catálogo de skills: desactivación como baja lógica con `PATCH`, sin `DELETE`

**Problema:** 2.2 pide alta, modificación y consulta de skills, y define que una skill puede estar activa o inactiva. Una skill inactiva no se puede declarar en un repertorio ni asociar como obligatoria, pero desactivarla no tiene efecto retroactivo: los repertorios, torneos y batallas que ya la usan siguen funcionando. Había que decidir cómo exponer el cambio de estado en la API y si existe una baja.

**Alternativas:**
1. `DELETE /skills/{id}` con borrado físico.
2. `DELETE /skills/{id}` como borrado lógico (marca la skill inactiva).
3. Endpoints de acción `POST /skills/{id}/activate` y `POST /skills/{id}/deactivate`.
4. `PUT /skills/{id}` con los seis atributos, incluido `isActive`.
5. `PATCH /skills/{id}` con `{ "isActive": bool }`, un `PUT` que reemplaza solo los cinco atributos descriptivos y ningún `DELETE`.

**Decisión y justificación:** opción 5.
- La letra no pide baja. Cuando la quiere la enumera: "eliminación" para usuarios (2.1) y "cancelación" para torneos (2.3). Para skills solo pide alta, modificación y consulta, y la desactivación cumple el rol de baja lógica.
- El borrado físico (1) rompe la no retroactividad. `PlayerSkill`, las skills obligatorias de un torneo y los lanzamientos de las batallas referencian la skill: o la clave foránea impide borrarla, o el borrado en cascada destruye historia, como la secuencia de skills lanzadas que muestra el detalle de una batalla (1.7).
- El `DELETE` lógico (2) contradice la semántica de HTTP. Después de un `DELETE` exitoso el recurso no debería existir, pero la skill inactiva se sigue consultando (`GET /skills/{id}` responde `isActive: false`) y se puede reactivar, algo que un `DELETE` no permite expresar.
- Los endpoints de acción (3) son estilo RPC: ponen verbos en la URI en lugar de representar un cambio de estado del recurso.
- `PATCH` es el verbo de la modificación parcial: cambia solo `isActive`, repetirlo deja el mismo estado y es reversible. Separarlo del `PUT` (4) evita que modificar el nombre de una skill la reactive o la desactive por accidente.
- La no retroactividad queda en el código y en los tests: el servicio solo cambia el estado y persiste, y el test del servicio verifica con `VerifyNoOtherCalls()` que no se dispara ninguna otra escritura. Las historias que consumen el catálogo (OD2-19, OD2-24) consultan `IsActive` en el momento de declarar o asociar una skill.

**Conceptos del curso:** REST (interfaz uniforme, semántica de los verbos HTTP, recursos en lugar de acciones), baja lógica, integridad referencial, TDD (el test del servicio como especificación de "sin efecto retroactivo").

**Evidencia:** PR #4; `SkillsController.SetActive` (`[HttpPatch("{id:int}")]`), `SkillService.SetActive`, test `DeactivatingSkillOnlyChangesItsState`; un `DELETE /api/v1/skills/{id}` responde 405; subcarpeta `skills / Activacion (PATCH)` de la colección de Postman.

**Propuesto por IA:** sí (Claude Code recomendó `PATCH` y no exponer `DELETE` al planificar OD2-22).

**Aceptado/Rechazado:** aceptado por el equipo al cerrar las decisiones de contrato de OD2-22.

---

## 2026-09-17 — Catálogo de skills: lectura pública, escrituras de Administrador y autorización diferida a OD2-18

**Problema:** 2.2 asigna la gestión del catálogo al Administrador, pero la consulta la necesitan también los jugadores (para elegir skills de su repertorio, 1.4) y los organizadores (para las obligatorias, 2.4). Además, el filtro de autenticación y autorización (OD2-18) todavía no existe.

**Alternativas:**
1. Todas las operaciones solo para Administrador.
2. Consulta para cualquier usuario autenticado y escrituras para Administrador.
3. Consulta anónima y escrituras para Administrador.
4. Sobre la autorización: esperar a OD2-18 para cerrar OD2-22, o cerrar OD2-22 con el punto de integración marcado y que OD2-18 lo conecte.

**Decisión y justificación:** opción 3, y cerrar OD2-22 sin esperar a OD2-18.
- El catálogo no tiene datos privados, y el detalle de un torneo (1.3), que es anónimo, ya expone sus skills obligatorias. Pedir autenticación para leerlo no protege nada.
- `POST`, `PUT` y `PATCH` llevan `// TODO auth: rol Administrador (OD2-18)`, como indica la definición de terminado de la guía del equipo para las historias que avanzan antes del filtro.
- El 2026-09-23 el equipo decidió cerrar OD2-22 y que OD2-18 se haga cargo de conectar el filtro en esos tres endpoints, sumar los tests de 401 y 403 y agregar los casos de Postman correspondientes (sin token y con token de Jugador). La autorización es transversal: resolverla en un filtro común evita que cada historia implemente su propia versión.
- Cerrado el 2026-09-30 en el PR #7: los tres endpoints llevan los filtros de autenticación y de rol Administrador (ver la entrada de ese día).

**Conceptos del curso:** mínimo privilegio, separación de aspectos transversales (la autorización en un filtro y no dentro de cada acción), REST (recursos de solo lectura públicos).

**Evidencia:** `SkillsController` (tres `// TODO auth`), carpeta `skills` de Postman sin token, comentario en OD2-18 con lo que queda pendiente.

**Propuesto por IA:** Claude Code propuso la lectura pública; diferir la autorización a OD2-18 fue decisión del equipo.

**Aceptado/Rechazado:** aceptado.

---

## 2026-09-17 — Validación de `Skill` en la entidad y DTOs con propiedades nullables

**Problema:** decidir dónde viven las reglas de 2.2 (código alfanumérico de 5 a 20 caracteres, nombre de 3 a 40, descripción de 20 a 300, categoría requerida, dificultad de 1 a 5) y de dónde sale el mensaje de error que ve el cliente.

**Alternativas:**
1. Data annotations en los DTOs (`[Required]`, `[StringLength]`), validadas automáticamente por `[ApiController]`.
2. Validación en el servicio.
3. Entidad con un constructor que valida y un método `Update()`.
4. Entidad con setters que validan, y DTOs con todas sus propiedades nullables que le pasan el valor tal cual al dominio.

**Decisión y justificación:** opción 4.
- Las reglas son del dominio. Con anotaciones (1) la regla queda en la capa de presentación y la entidad acepta estados inválidos por cualquier otro camino. Además `[ApiController]` respondería con su propio `ValidationProblemDetails` y rompería el cuerpo de error único `{ status, error, message, details }`.
- Los setters que validan dan el ciclo de TDD más limpio (un test rojo, una guarda en un setter) y funcionan con el inicializador de objetos que usa `ToEntity()`. En OD2-33 EF Core se configura con `PropertyAccessMode.Field` para no revalidar al cargar desde la base.
- Con los DTOs nullables, un campo faltante llega como `null` al setter, que lo rechaza con el mensaje del dominio: todo mensaje de validación sale de un único lugar, `Skill`.
- `SkillCategory` arranca en 1, así que el valor 0 (categoría ausente en el JSON) queda fuera del enum y "categoría requerida" se valida con `Enum.IsDefined`.
- El texto se recorta antes de validarlo, para que `"   "` no pase como un nombre de 3 caracteres.

**Conceptos del curso:** Information Expert (GRASP), encapsulamiento e invariantes de la entidad, TDD con triangulación, DRY (la guarda `TrimmedWithLengthBetween` surgió de un refactor al aparecer la duplicación entre código, nombre y descripción).

**Evidencia:** `src/FarmeORT.Domain/Skill.cs` y `SkillCategory.cs`; 30 tests en `tests/FarmeORT.Domain.Tests/SkillTests.cs` con su historial rojo/verde/refactor en el PR #4; 100 % de líneas y ramas de `Domain`; los tests de valores límite aceptados se validaron con una mutación de las guardas (`<` por `<=`), que ninguno de los tests anteriores detectaba. Diagramas de secuencia de alta, modificación y activación en `docs/diagramas/secuencia-catalogo-skills.asta` (exportados a `secuencia-catalogo-skills-alta.png`, `-modificacion.png` y `-activacion.png`): cada setter de `Skill` valida su atributo en un fragmento `break` con su 400, y el servicio controla código duplicado (409) y skill inexistente (404) antes de modificar.

**Propuesto por IA:** sí (Claude Code propuso los setters que validan y los DTOs nullables al planificar OD2-22).

**Aceptado/Rechazado:** aceptado.

---

## 2026-09-17 — Mapeo DTO ↔ entidad en `Models` y un único `SkillRequest`

**Problema:** decidir dónde se convierte el JSON en entidad y la entidad en JSON sin poner lógica en el controller ni hacer que el servicio conozca los DTOs.

**Alternativas:**
1. Mapeo dentro del controller.
2. Servicio que recibe y devuelve DTOs.
3. Una clase mapper aparte, o AutoMapper.
4. Métodos `ToEntity()` / `FromEntity()` en los records de `FarmeORT.Models`, que pasa a referenciar `Domain`.
5. Sobre la 4: un request por operación (`CreateSkillRequest` y `UpdateSkillRequest`) o uno compartido.

**Decisión y justificación:** opción 4 con un único `SkillRequest`.
- El servicio trabaja con entidades: si cambia el JSON no se tocan ni `SkillService` ni sus tests, y otras historias pueden reutilizarlo sin pasar por HTTP.
- El controller queda en una línea por endpoint, sin lógica.
- AutoMapper sería una dependencia nueva para tres conversiones triviales, y una clase mapper por DTO no aporta nada sobre un método en el propio record.
- El `PUT` reemplaza exactamente los mismos cinco atributos que el alta, así que dos records idénticos con el mismo `ToEntity()` eran duplicación. Si algún día divergen, se separan.

**Conceptos del curso:** separación de responsabilidades por capa, dirección de dependencias (`Models` depende de `Domain`, nunca al revés), DRY, YAGNI.

**Evidencia:** `src/FarmeORT.Models/Skills/*.cs`; commit `refactor: renombrar CreateSkillRequest a SkillRequest [refactor]` en el PR #4.

**Propuesto por IA:** sí. Claude Code propuso el mapeo en `Models` al planificar; el plan original tenía dos requests, y durante la implementación Claude propuso unificarlos con un refactor preparatorio y lo informó al equipo.

**Aceptado/Rechazado:** aceptado.

---

## 2026-09-17 — `ISkillRepository` específico, predicado como `Expression` y repositorio in-memory temporal

**Problema:** definir el contrato de acceso a datos del catálogo antes de tener EF Core (OD2-33 y OD2-36), con dos reglas que tocan datos: la unicidad del código (también al modificar una skill) y los filtros del listado.

**Alternativas:**
1. Un `IRepository<T>` genérico.
2. Una interfaz específica con `ExistsByCode(code, excludeSkillId)` y `GetAll(Expression<Func<Skill, bool>>)`.
3. `GetAll(Func<Skill, bool>)`, o un método por combinación de filtros.

**Decisión y justificación:** opción 2.
- El genérico escondería la regla de unicidad del `PUT` detrás de un predicado suelto; con `excludeSkillId` la regla queda escrita en el contrato.
- `Expression` y no `Func`, por dos motivos. En OD2-36 EF Core la traduce a SQL sin cambiar la firma. Y en los tests con Moq el predicado capturado se compila y se aplica a una lista, así que los filtros se prueban de verdad. Ojo: el filtro por nombre usa `Contains(..., OrdinalIgnoreCase)`, que EF Core no traduce; en OD2-36 alcanza con `Contains`, porque la collation por defecto de SQL Server no distingue mayúsculas.
- La unicidad del código no distingue mayúsculas (`AURA01` y `aura01` son el mismo código), igual que con esa collation, para que el comportamiento no cambie al pasar a EF Core.
- `InMemorySkillRepository` se registra como Singleton y es temporal hasta OD2-36; permite ejercitar la API con Postman. Se escribió con TDD para que `DataAccess` no quede sin cobertura.

**Conceptos del curso:** ISP (una interfaz a medida de su cliente), DIP, patrón Repository, test doubles con Moq.

**Evidencia:** `src/FarmeORT.IDataAccess/ISkillRepository.cs`, `src/FarmeORT.DataAccess/InMemorySkillRepository.cs` y sus 7 tests, `SkillServiceTests.StubCatalog`, commit `refactor: ExistsByCode admite excluir una skill del chequeo [refactor]` en el PR #4.

**Propuesto por IA:** sí. La interfaz específica y el `Expression` se propusieron al planificar; la unicidad sin distinguir mayúsculas la propuso Claude Code durante la implementación y la informó al equipo.

**Aceptado/Rechazado:** aceptado.

---

## 2026-09-23 — Errores de binding y de JSON con el cuerpo de error único, y enums como texto

**Problema:** ante un JSON malformado, un body vacío o un tipo erróneo (`"difficulty": "cinco"`), `[ApiController]` responde por su cuenta con un `ValidationProblemDetails` y rompe el cuerpo único `{ status, error, message, details }`. Son tres de los casos que la letra exige en las pruebas elaboradas de Postman. Además, `SkillCategory` es el primer enum que cruza la API y por defecto viaja como número.

**Alternativas:**
1. Dejar el comportamiento por defecto.
2. Desactivar el filtro automático (`SuppressModelStateInvalidFilter`) y revisar `ModelState` en cada acción.
3. Una `InvalidModelStateResponseFactory` global que arme el `ErrorResponse`.
4. Sobre los enums: número o `JsonStringEnumConverter`.

**Decisión y justificación:** opción 3 y enums como texto.
- Un único lugar, análogo al `ExceptionFilter`, sin lógica en los controllers y testeable por separado (`InvalidModelStateResponse`). El mensaje es genérico, en español, y las fallas concretas del binding van en `details`: es el primer uso de `details`, como se había previsto en la entrada del 2026-09-15.
- La categoría viaja como `"Gestual"` y no como `1`: se lee en Postman y en la documentación, y el contrato no depende del orden de los valores del enum.
- Limitación conocida: una ruta que no cumple la restricción de tipo (`GET /api/v1/skills/abc`) o un verbo no soportado responden 404 o 405 con el body vacío, no con `ErrorResponse`.

**Conceptos del curso:** contrato de API consistente (REST), separación de responsabilidades, OCP (aplica a todos los controllers futuros sin tocarlos).

**Evidencia:** `src/FarmeORT.WebApi/Filters/InvalidModelStateResponse.cs` y su test, `src/FarmeORT.WebApi/Program.cs`, casos "Tipo erroneo", "Vacio - body {}" y "Formato invalido" de la colección de Postman (60 de 60 en verde el 2026-09-23).

**Propuesto por IA:** sí (Claude Code detectó que esos tres casos de Postman romperían el contrato del cuerpo de error).

**Aceptado/Rechazado:** aceptado.

---

## 2026-09-30 — Sesiones con token opaco, filtros de autenticación y de rol, y administrador inicial temporal

**Problema:** 1.1 pide login y logout, y casi todas las funcionalidades dependen del rol del usuario autenticado. Había que decidir el formato del token, cómo viaja en el request, cuánto dura una sesión, dónde se resuelven la autenticación y la autorización, y cómo se consigue un Administrador cuando el registro solo crea jugadores.

**Alternativas:**
1. JWT firmado, autocontenido, que el servidor valida sin guardar estado.
2. Token opaco aleatorio que el servidor guarda asociado al usuario.
3. Sobre el header: `Authorization: Bearer <token>` o `Authorization: <token>`.
4. Sobre la duración: sesiones con expiración, o válidas hasta el logout.
5. Sobre la autorización: chequear el rol dentro de cada acción, o filtros reutilizables por atributo.
6. Sobre el Administrador: esperar al seed de datos de prueba (OD2-45), o precargar uno en memoria al arrancar.

**Decisión y justificación:** token opaco, `Authorization: <token>` sin esquema, sesiones sin expiración, dos filtros por atributo y un administrador precargado en memoria.
- **Token opaco (2).** Un JWT no se puede invalidar antes de que venza sin guardar una lista de tokens revocados, y 1.1 pide un logout que invalide la sesión. Con el token opaco, `DELETE /api/v1/sessions` borra la sesión del repositorio y el token deja de servir en el request siguiente. Son 32 bytes de `RandomNumberGenerator` en hexadecimal, sin información del usuario adentro.
- **Header sin `Bearer`.** El plan del equipo ya había fijado `Authorization: <token>`. No hay rechazo especial para `Bearer <token>`: como el valor completo no coincide con ninguna sesión, responde 401 igual que un token desconocido.
- **Sin expiración y con varias sesiones por usuario.** La letra no pide expiración, y cada login crea una sesión nueva sin cerrar las anteriores (por ejemplo, Postman y otro cliente a la vez). El logout revoca solo el token con el que se hace. Si hiciera falta expiración, se agrega una fecha en `Session` y un chequeo en `SessionService.GetUserByToken`, sin tocar los filtros.
- **Credenciales.** El email no distingue mayúsculas y la contraseña se compara exacta. Email inexistente y contraseña incorrecta devuelven el mismo 401 con el mismo mensaje, para no revelar qué emails están registrados. Si falta el email o la contraseña es un request mal formado y responde 400, consistente con la frontera 400/409.
- **Dos filtros (5).** `[AuthenticationFilter]` resuelve el token, guarda el `User` en `HttpContext.Items` y responde 401 si no hay sesión. `[AuthorizationFilter(Role.X)]` lee ese usuario y responde 403 si el rol no coincide. El `Order` de los atributos garantiza que la autenticación corra antes que el rol sin importar en qué orden se escriban, y el filtro de rol responde 401 si no encuentra usuario (falla cerrado). El filtro de autenticación captura `UnauthorizedException` porque el `ExceptionFilter` global no atrapa lo que se lanza en un filtro de autorización; la regla de no usar `try/catch` sigue valiendo para los controllers. Con los filtros se protegieron las escrituras de skills, que habían quedado pendientes en la entrada del 2026-09-17.
- **Administrador inicial (6).** Sin un Administrador, las escrituras de skills quedaban inaccesibles hasta el seed. `InMemoryAdministratorBootstrap` carga un administrador fijo (`admin@farmeort.local`) al arrancar la API, y la colección de Postman hace login con él en "Login admin" y guarda `{{adminToken}}`. Es temporal: se reemplaza por el seed persistente de EF Core.
- `InMemorySessionRepository` es Singleton y temporal hasta EF Core, igual que los demás repositorios en memoria. Hereda la misma limitación: no soporta requests concurrentes.

**Evolución del diseño (2026-10-07):**

- **Persistencia de sesiones.** El repositorio temporal `InMemorySessionRepository` fue reemplazado por una implementación con EF Core. Las sesiones se almacenan en la base de datos y el repositorio utiliza un ciclo de vida Scoped. Se mantiene la decisión original de utilizar tokens opacos, permitir múltiples sesiones y no incorporar expiración automática.

- **Verificación de credenciales.** La comparación directa entre la contraseña recibida y `User.Password` fue reemplazada por `IPasswordHasher.Verify`, utilizando el hash almacenado en `User.PasswordHash`. La contraseña original ya no se persiste. Se mantiene la distinción entre mayúsculas, minúsculas y espacios, así como la respuesta 401 con el mismo mensaje genérico ante credenciales inválidas. No existe compatibilidad con contraseñas antiguas en texto plano.

- **Bootstrap persistente.** El bootstrap temporal en memoria fue reemplazado por `AdministratorBootstrap`, que crea las cuentas iniciales de Administrador y Organizador mediante `IUserService.Create`. De esta forma, ambas utilizan la misma validación y generación de hashes que el resto de los usuarios. El bootstrap conserva su comportamiento idempotente y no reemplaza identidades ya existentes, incluso si tienen baja lógica.

- **Contrato HTTP conservado.** El login continúa exponiéndose mediante `POST /api/v1/sessions`, con respuesta 200 y el token; el logout mantiene `DELETE /api/v1/sessions` con respuesta 204. El token continúa enviándose directamente en `Authorization`, sin el prefijo `Bearer`.

Las decisiones y pruebas específicas del almacenamiento seguro de contraseñas se documentan en la entrada «2026-10-07 — Hash seguro de contraseñas».

**Conceptos del curso:** separación de aspectos transversales (autenticación y autorización en filtros y no en cada acción), mínimo privilegio y fallar cerrado, sesiones con estado en el servidor frente a tokens autocontenidos, inyección por interfaz (`ISessionService`, `ISessionRepository`), YAGNI (sin expiración mientras la letra no la pida).

**Evidencia:** PR #7 (`feature/login-auth` → `develop`, mergeado el 2026-09-30); `src/FarmeORT.BusinessLogic/SessionService.cs`, `src/FarmeORT.WebApi/Filters/AuthenticationFilter.cs`, `AuthorizationFilter.cs`, `InvalidSessionResponse.cs`, `src/FarmeORT.WebApi/Bootstrap/InMemoryAdministratorBootstrap.cs`, `SkillsController` con los dos filtros en `POST`, `PUT` y `PATCH`; tests en `SessionServiceTests`, `AuthenticationFilterTests`, `AuthorizationFilterTests` y `SessionIntegrationTests`; carpeta `sessions` y request "Login admin" de la colección de Postman.

**Propuesto por IA:** sí. La implementación se hizo con apoyo de Codex (según la descripción del PR #7). En la revisión, Claude Code señaló que faltaba proteger las escrituras de skills, pidió 400 en lugar de 401 para campos faltantes y quitar el rechazo explícito de `Bearer`, y detectó que sin un Administrador inicial esas escrituras quedaban inaccesibles y la carpeta `skills` de Postman se rompía.

**Aceptado/Rechazado:** aceptado; todos los cambios de la revisión se incorporaron antes del merge.

---

## 2026-10-01 — Mantenimiento de usuarios: baja lógica, restricciones por compromisos activos y revocación de sesiones

**Problema:** 2.1 exige que el Administrador pueda crear, modificar, eliminar y consultar usuarios. Había que decidir si la eliminación era física o lógica, qué ocurría con las sesiones de un usuario eliminado, cómo tratar el cambio de rol cuando el usuario ya participa de otras funcionalidades del sistema y qué estado inicial debía tener un jugador creado por un Administrador.

**Alternativas:**
1. Eliminar físicamente la fila de `User`, o realizar una baja lógica conservando el usuario y su historia.
2. Mantener las sesiones activas después de la baja, o invalidarlas inmediatamente.
3. Permitir cualquier cambio de rol y dejar que las demás funcionalidades fallen después, o impedir cambios que contradigan compromisos activos del usuario.
4. Asignar ELO únicamente en el autorregistro de jugadores, o garantizar el mismo ELO inicial para cualquier usuario que sea creado con rol `Player`.

**Decisión y justificación:**
- **Baja lógica (1).** `User` no se elimina físicamente: se marca como eliminado. Las consultas y el login normales excluyen usuarios dados de baja, pero la información histórica puede seguir siendo referenciada por torneos, inscripciones, batallas y otras entidades que ya existían antes de la baja. Esto evita romper integridad referencial o perder historia.
- **Revocación de sesiones (2).** Al eliminar un usuario se eliminan también sus sesiones activas. Una baja no debe dejar tokens todavía utilizables: desde ese momento el usuario no puede continuar operando con una sesión emitida previamente.
- **Compromisos activos (3).** No se permite eliminar ni cambiar de rol a un usuario cuando ese cambio dejaría inconsistente una responsabilidad activa del sistema. En particular, no puede darse de baja un jugador con batallas sin resolver ni uno con una inscripción `Accepted` en un torneo no finalizado ni cancelado, y tampoco un organizador con torneos todavía activos. Además, el Administrador no puede eliminarse ni modificarse a sí mismo. La misma idea se aplica a los cambios de rol: no se permite quitar un rol si el usuario todavía mantiene compromisos que dependen de él.
- Las restricciones se verifican antes de mutar la entidad. Si alguna falla, el `User` almacenado permanece sin cambios, manteniendo la atomicidad de la operación aun cuando el repositorio devuelva la misma instancia que se está modificando.
- **ELO inicial (4).** Todo usuario, ya sea creado mediante autorregistro o por el Administrador, comienza con ELO 1200: `UserService.Create` asigna `User.InitialElo` sin distinguir rol ni endpoint. Para Organizadores y Administradores el valor no tiene uso, porque solo los jugadores participan en batallas y en el ranking.
- La creación administrativa permite los roles `Player`, `Organizer` y `Administrator`. El autorregistro sigue siendo un caso separado y siempre fuerza `Player`, por lo que no se reutiliza el endpoint administrativo para registrar jugadores anónimos.
- Email y nickname mantienen sus reglas de unicidad al crear y modificar. En una modificación, conservar los valores actuales del propio usuario no produce conflicto; el chequeo excluye al usuario que se está editando.
- La baja es idempotente desde la perspectiva del recurso: una vez que el usuario quedó eliminado deja de aparecer en las consultas normales y una operación posterior sobre ese usuario se trata como recurso inexistente.
- La autorización general se mantiene fuera del servicio mediante los filtros: todos los endpoints de `/users` requieren autenticación y rol `Administrator`. Las reglas que dependen del usuario concreto o de su estado se resuelven en la lógica de negocio.

**Conceptos del curso:** baja lógica e integridad referencial, consistencia entre agregados, autorización por rol frente a reglas de negocio, atomicidad de las operaciones, separación de responsabilidades, TDD e inyección por interfaces.

**Evidencia:** rama de mantenimiento de usuarios (OD2-20). `UserService` implementa alta, modificación, baja y consulta; `User.MarkDeleted()` representa la baja lógica; los repositorios excluyen usuarios eliminados de las consultas normales. La baja revoca las sesiones del usuario y valida previamente que no sea el propio Administrador y que no tenga batallas sin resolver, inscripciones aceptadas en torneos activos ni torneos activos que dependan de su rol. Los tests cubren alta administrativa, filtros de consulta, modificación, unicidad, restricciones de cambio de rol, baja lógica, revocación de sesiones y rechazo cuando existen compromisos activos. La WebApi expone `GET /users`, `GET /users/{id}`, `POST /users`, `PUT /users/{id}` y `DELETE /users/{id}`, todos restringidos al Administrador.

**Propuesto por IA:** sí. Ciapessoni desarrolló la funcionalidad con apoyo de Codex en el análisis de las reglas, ciclos TDD, revisión de atomicidad y tratamiento de la baja lógica.

**Aceptado/Rechazado:** aceptado. Se eligió baja lógica con revocación de sesiones y protección de compromisos activos en lugar de borrado físico o cambios de rol que pudieran dejar referencias inconsistentes.

---

## 2026-10-01 — Repertorio del jugador: sub-recurso propio, `PlayerSkill` como relación con atributos y baja protegida

**Problema:** 1.4 permite que un Jugador consulte su repertorio, declare una skill indicando su nivel de dominio y quite una skill previamente declarada. Había que decidir cómo representar la relación jugador–skill, cómo identificar al jugador en la API, qué condiciones se validan al declarar una skill y qué ocurre si intenta quitar una skill que ya es obligatoria en un torneo en el que participa.

**Alternativas:**
1. Guardar en `User` una lista simple de ids de skills, o modelar una entidad `PlayerSkill` que represente la relación y sus propios atributos.
2. Exponer `/players/{playerId}/skills` y comprobar que el id coincida con el usuario autenticado, o utilizar `/players/me/skills`.
3. Permitir declarar cualquier skill existente, o exigir además que esté activa y que no haya sido declarada previamente.
4. Permitir siempre quitar una skill del repertorio, o impedirlo cuando esa skill sea obligatoria en un torneo todavía relevante para el jugador.

**Decisión y justificación:**
- **`PlayerSkill` como relación con atributos (1).** El repertorio no es solo una colección de referencias a `Skill`: cada declaración tiene información propia, como `Level` y `DeclarationDate`. Por eso se modela explícitamente `PlayerSkill`, vinculando un jugador con una skill. La pareja jugador–skill es única: una misma skill no puede declararse dos veces en el repertorio del mismo jugador.
- **`/players/me/skills` (2).** La letra solo permite al Jugador administrar su propio repertorio. Incluir `playerId` en la URI obligaría a aceptar un dato que siempre debe coincidir con el usuario autenticado y luego validarlo. `me` expresa directamente que el jugador se obtiene de la sesión y evita una autorización redundante sobre un id proporcionado por el cliente.
- **Consulta y modificación separadas.** `GET /players/me/skills` devuelve el repertorio actual; `POST` sobre esa colección crea una nueva declaración y `DELETE /players/me/skills/{skillId}` elimina la relación. No se modifica el catálogo de skills: activar, desactivar o editar una `Skill` sigue siendo responsabilidad del Administrador.
- **Declaración de una skill (3).** La skill debe existir, estar activa y no encontrarse ya declarada por el jugador. El nivel de dominio pertenece a la declaración y debe estar entre 1 y 5. Una skill inactiva no puede incorporarse a un repertorio nuevo, pero desactivarla posteriormente no elimina declaraciones históricas ya existentes.
- **Fecha de declaración.** El cliente informa `declarationDate` al declarar la skill. Es obligatoria y `PlayerSkill` rechaza una fecha posterior al día actual con 400.
- **Baja protegida (4).** Quitar una skill del repertorio se rechaza si esa skill es obligatoria en un torneo no finalizado ni cancelado en el que el jugador mantiene una inscripción `Accepted`. Permitir la baja dejaría al jugador incumpliendo una condición que ya era necesaria para participar en ese torneo. Una vez que el torneo deja de ser relevante por su estado, la restricción deja de aplicar.
- La validación de existencia y estado de la skill se realiza a través del catálogo; la comprobación de si puede quitarse consulta los torneos/inscripciones correspondientes. El controller solo obtiene al usuario autenticado y delega la operación al servicio.
- La API está restringida al rol `Player`. Un Administrador u Organizador no administra repertorios ajenos mediante estos endpoints.

**Conceptos del curso:** clase de asociación y relaciones con atributos, encapsulamiento de invariantes, REST y sub-recursos, autorización basada en el usuario autenticado, integridad entre reglas de distintos agregados, inyección por interfaces y TDD.

**Evidencia:** rama `feature/repertorio` (OD2-19). `PlayerSkill` representa la declaración de una skill por un jugador; el servicio de repertorio utiliza los repositorios de usuarios, skills y repertorio para consultar, declarar y quitar skills. La WebApi expone `GET`, `POST` y `DELETE` bajo `/api/v1/players/me/skills`. Los tests cubren nivel de dominio, skill inexistente, skill inactiva, declaración duplicada, consulta del repertorio y rechazo de la baja cuando la skill es obligatoria en un torneo activo. La colección de Postman mantiene los mismos escenarios de éxito y rechazo.

**Propuesto por IA:** sí. Ciapessoni desarrolló la funcionalidad con apoyo de Codex en el análisis del modelo, diseño del servicio, TDD y revisión de las reglas de declaración y eliminación.

**Aceptado/Rechazado:** aceptado. Se eligió `PlayerSkill` como relación con atributos, `/players/me/skills` para operar exclusivamente sobre el repertorio propio y la protección de skills obligatorias mientras exista una participación activa que dependa de ellas.

---

## 2026-10-03 — Torneos: cancelar con `PATCH` de estado, fechas `DateOnly` validadas juntas y transiciones en la entidad

**Problema:** 2.3 pide alta, modificación y cancelación de torneos. El ticket OD2-23 dejaba abierto cómo exponer la cancelación ("`DELETE` o `PATCH` de estado, decidir junto con *finalizar* de 2.5"). Además había que decidir el tipo de las fechas, dónde validar "fin posterior a inicio" (una regla que relaciona dos atributos), dónde viven las reglas de estado (solo se modifica Abierto, solo se cancela Abierto o En curso, cascada a inscripciones) y cómo responder los rechazos del organizador.

**Alternativas:**
1. Cancelar con `DELETE /tournaments/{id}` y finalizar (2.5) con `POST /tournaments/{id}/finalization`.
2. Endpoints de acción `POST /tournaments/{id}/cancel` y `POST /tournaments/{id}/finish`.
3. `PATCH /tournaments/{id}` con `{ "status": "Cancelled" }`, y en 2.5 el mismo `PATCH` con `Finished`.
4. Sobre las fechas: `DateTime` con setters independientes, o `DateOnly` con un método `SetDates(inicio, fin)` que valida las dos juntas.
5. Sobre las reglas de estado: en `TournamentService`, o en métodos de `Tournament` (`EnsureIsOpen()`, `Cancel()`).

**Decisión y justificación:** opciones 3, `DateOnly` con `SetDates` y transiciones en la entidad.
- **`PATCH` de estado (3).** Es el mismo criterio que la entrada del 2026-09-17 para skills: un torneo cancelado sigue existiendo y se consulta (la letra en 1.3 solo lo oculta a los anónimos), así que un `DELETE` exitoso que deja el recurso consultable contradice la semántica de HTTP. Los endpoints de acción (2) son estilo RPC. Por ahora el `PATCH` solo acepta `Cancelled` (otro valor es 400); 2.5 agrega `Finished`, y pasar a En curso lo hace la generación de la primera ronda, no este endpoint.
- **`DateOnly` y `SetDates`.** El modelo de dominio ya definía las fechas como `DateOnly`: un torneo dura días y "inicio ≥ hoy" se compara por día, sin horas ni zonas horarias. Con dos setters independientes, "fin > inicio" depende del orden de asignación (y una modificación que corre ambas fechas hacia adelante falla a la mitad), así que las dos fechas se asignan juntas en un método que valida ambas reglas.
- **Transiciones en la entidad (5).** `Tournament.EnsureIsOpen()` y `Tournament.Cancel()` conocen el estado y la cascada (las inscripciones Aceptadas pasan a Canceladas; las Eliminadas quedan como historia), y se prueban en `Domain.Tests` sin mocks. El servicio orquesta: busca, valida contra los repositorios y persiste. La cascada a batallas se agrega en 2.5, cuando existan.
- **Cupo al modificar.** Por la aclaración del foro (10/09), el cupo no puede bajar de las inscripciones Aceptadas (409). Lo valida el setter de `Capacity`, y el servicio lo asigna antes que el resto de los atributos para que un rechazo no deje el torneo modificado a medias (con el repositorio en memoria el torneo guardado es la misma instancia).
- **Organizador.** Inexistente es 404 (`UserNotFound`); existente sin rol Organizador es 409 (`OrganizerRoleRequired`), porque el request está bien formado y choca con el estado del sistema (frontera 400/409). Si falta `organizerId` es 400. Para poder crear torneos desde Postman antes de 2.1, el bootstrap en memoria siembra también un organizador (`organizador@farmeort.local`, usuario 2), con la misma temporalidad que el administrador.

**Conceptos del curso:** REST (semántica de los verbos, recursos en lugar de acciones), modelo de dominio rico frente a anémico (las transiciones de estado en la entidad), invariantes que involucran varios atributos, frontera 400/409, TDD (un test por commit rojo en cada capa).

**Evidencia:** PR #9 (`feature-Torneo-JuanManuel` → `develop`); `Tournament.SetDates`, `EnsureIsOpen`, `Cancel` y el setter de `Capacity`; `TournamentService`, `TournamentsController` (`[HttpPatch("{id:int}")]`), `SetTournamentStatusRequest`; tests `TournamentTests`, `RegistrationTests`, `TournamentServiceTests` (`RejectedUpdateLeavesTournamentUnchanged`), `TournamentsControllerTests` y `TournamentIntegrationTests`; carpeta `tournaments` de la colección de Postman (38 requests, ejecutada con newman sin fallas).

**Propuesto por IA:** sí. Claude Code propuso el `PATCH` de estado, `DateOnly` con `SetDates`, las transiciones en la entidad y el organizador sembrado, y detectó en TDD el caso de la modificación rechazada que dejaba el torneo a medias.

**Aceptado/Rechazado:** aceptado por Manuel al planificar OD2-23 (el `PATCH` se eligió entre las dos opciones del ticket).

---

## 2026-10-03 — Skills obligatorias: sub-recurso con `PUT` del conjunto, propiedad del torneo en el servicio y chequeo del repertorio de los inscriptos

**Problema:** 2.4 pide que el organizador defina hasta 2 skills obligatorias activas para su torneo Abierto, y que se rechace indicando qué jugadores no cumplen si algún inscripto no las tiene declaradas. Había que decidir el contrato del endpoint, si la consulta es pública, dónde se valida que el organizador sea el dueño del torneo (el filtro de rol solo sabe el rol), y cómo chequear el repertorio de los inscriptos cuando `Registration` no conocía a su jugador y el repertorio (1.4) estaba en una rama sin mergear.

**Alternativas:**
1. Endpoints por skill: `POST /tournaments/{id}/mandatory-skills/{skillId}` y `DELETE` para quitarla.
2. `PUT /tournaments/{id}/mandatory-skills` con el conjunto completo (`{ "skillIds": [...] }`), que reemplaza al anterior.
3. Incluir `mandatorySkillIds` en el `PUT /tournaments/{id}` de 2.3.
4. Sobre la propiedad del torneo: un filtro nuevo que cargue el torneo, o una regla en el servicio que recibe al usuario autenticado.
5. Sobre el repertorio: esperar a que se mergee 1.4, o traer a esta rama copias idénticas de `PlayerSkill`, `IPlayerSkillRepository` y su repositorio en memoria.

**Decisión y justificación:** opciones 2, 4 en el servicio y 5 con copias idénticas.
- **`PUT` del conjunto (2).** El límite de 2 y "sin repetidas" son reglas sobre el conjunto, no sobre cada skill: con `POST`/`DELETE` por skill (1) habría que validar contra el estado guardado en cada llamada y no se puede pasar de `{A, B}` a `{C, D}` sin un estado intermedio. Con `PUT` el request es idempotente y `[]` deja el torneo sin obligatorias. No va en el `PUT` del torneo (3) porque son de distinto actor: el torneo lo modifica el Administrador y las obligatorias el Organizador. La respuesta devuelve las skills completas, no solo los ids.
- **Consulta pública.** `GET /tournaments/{id}/mandatory-skills` no pide token, con el mismo criterio que el catálogo (entrada del 2026-09-17): el detalle de torneo de 1.3 es anónimo y ya las expone.
- **Propiedad en el servicio (4).** `[AuthorizationFilter(Role.Organizer)]` corta a los demás roles con 403; que sea el organizador de *ese* torneo depende del torneo guardado, así que lo valida `TournamentService` con `NotTournamentOrganizerException` (hereda de `ForbiddenException`, 403). Un filtro que cargue el torneo (4) duplicaría la búsqueda y movería una regla de negocio a la WebApi.
- **Orden de las validaciones.** Torneo inexistente (404), organizador ajeno (403), torneo no Abierto (409, reusa `EnsureIsOpen()`), skill inexistente (404), inactiva (409, reusa `InactiveSkillException` de 1.4), inscriptos sin la skill (409) y recién al final la asignación, donde `Tournament.RequiredSkillIds` rechaza más de 2 o repetidas (400). Lo que choca con el estado guardado va antes de asignar, para no dejar el torneo modificado a medias.
- **Inscriptos (5).** `Registration` ahora recibe su `User` en el constructor (es la clase de asociación jugador–torneo del modelo de dominio; 1.5 la completa). Solo se controlan las inscripciones Aceptadas, y el 409 `PlayersMissingMandatorySkill` lista los nicknames de todos los que no tienen alguna de las skills. Para no bloquearse con 1.4, los archivos del repertorio se copiaron idénticos de `feature/repertorio`, así el merge no genera conflicto. La descripción del PR se lo señala a Ciapessoni (repertorio) y a Rodríguez (`Registration`).

**Conceptos del curso:** REST (sub-recursos, idempotencia de `PUT`), autorización por rol frente a autorización sobre el recurso, frontera 400/403/409, inyección por interfaz (`ISkillRepository`, `IPlayerSkillRepository` en `TournamentService`), TDD (un test por commit rojo).

**Evidencia:** rama `feature/skills-obligatorias` (OD2-24); `TournamentService.SetMandatorySkills` y `GetMandatorySkills`, `TournamentsController` (`[HttpPut("{id:int}/mandatory-skills")]`, `[HttpGet("{id:int}/mandatory-skills")]`), `SetMandatorySkillsRequest`, `NotTournamentOrganizerException`, `PlayersMissingMandatorySkillException`, `Registration(User player)`; tests en `TournamentServiceTests`, `TournamentTests`, `RegistrationTests`, `TournamentsControllerTests` y `TournamentIntegrationTests`; subcarpeta "Skills obligatorias" de la carpeta `tournaments` de Postman (newman sin fallas).

**Propuesto por IA:** sí. Claude Code propuso el `PUT` del conjunto con `skillIds`, la consulta pública, la validación de propiedad en el servicio, rechazar repetidas y el orden de validaciones; también detectó que `Registration` no conocía a su jugador y que el repertorio estaba sin mergear.

**Aceptado/Rechazado:** aceptado por Manuel, que eligió traer las copias del repertorio y agregar el jugador a `Registration` en lugar de esperar a 1.4 y 1.5.

---

## 2026-10-03 — Persistencia con EF Core Code First: enums como texto, token como clave e ids identity

**Problema:** OD2-33 pide pasar de repositorios en memoria a SQL Server con EF Core. Había que decidir cómo se genera el esquema, cómo se guardan los enums y la sesión, qué estrategia de ids usar, cómo mapear entidades que reciben sus navegaciones por constructor (`Session`, `Registration`, `PlayerSkill`) y las que no tienen id ni clave foránea propia, y qué hacer con `Round`, `Battle`, `BattleParticipant` y `BattleTurn`, que el ticket lista pero todavía no existen en el dominio.

**Alternativas:**
1. Esquema: Database First (crear tablas a mano y mapear) o Code First con migraciones.
2. Enums: como `int` (default de EF) o como texto.
3. Sesión: id numérico propio más token con índice único, o el token como clave primaria.
4. Ids: `int` identity de SQL Server o `Guid` generados en la aplicación.
5. Entidades con navegaciones por constructor: agregarles `Id`/FK públicos y setters, o un constructor privado sin parámetros y propiedades sombra (shadow) para lo que es de persistencia.
6. Entidades de batallas: crearlas vacías para tener los `DbSet` o mapearlas cuando existan.

**Decisión y justificación:**
- **Code First (1).** El modelo nace del dominio y las migraciones versionan el esquema junto con el código; `dotnet ef database update` reproduce la base en cada máquina cambiando solo la connection string (variable de entorno `ConnectionStrings__FarmeORT` si la instancia no es `.\SQLEXPRESS`).
- **Enums como texto (2)**, con `ConfigureConventions` (`nvarchar(20)`). La base se lee sin tabla de códigos, es coherente con la API que ya los expone como texto (entrada del 2026-09-23) y reordenar un enum no corrompe los datos guardados.
- **Token como clave (3).** El token opaco ya es único y es lo único por lo que se busca una sesión; un id aparte no aporta nada. La sesión tiene borrado en cascada con su usuario.
- **`int` identity (4)**, porque el dominio, los DTOs y las rutas (`/{id:int}`) ya usan `int` y los repositorios en memoria asignan ids consecutivos: el cambio a EF no altera el contrato.
- **Constructor privado y propiedades sombra (5).** `Session`, `Registration` y `PlayerSkill` reciben un constructor privado sin parámetros (EF no puede pasar navegaciones por constructor); el dominio público sigue igual. La FK de `Registration` a su torneo, su id y la clave compuesta `(PlayerId, SkillId)` de `PlayerSkill` son sombra: son detalles de la base, no del dominio. `User` se materializa por su constructor y `Skill`/`Tournament` escriben en sus campos privados, así EF no repite las validaciones de los setters. `Tournament.RequiredSkillIds` se guarda como colección primitiva (JSON) porque el dominio guarda ids.
- **Índices únicos** en email y nickname de usuario y en código de skill y de torneo, como red de seguridad de las reglas que ya validan los servicios (409).
- **Borrado:** cascada de usuario a sesiones y repertorio y de torneo a inscripciones; `Restrict` en organizador, campeón, jugador inscripto y skill del repertorio, porque SQL Server rechaza múltiples caminos de cascada y borrar una skill o un jugador no debe llevarse historia de torneos.
- **Batallas (6):** se mapean en OD2-36 al crear `Round`, `Battle`, `BattleParticipant` y `BattleTurn`, con su propia migración; crear clases vacías ahora sería diseñar el dominio desde la persistencia.

**Conceptos del curso:** ORM y Code First, migraciones, Fluent API, propiedades sombra, independencia del dominio respecto de la persistencia, inyección del contexto con `AddDbContext`, tests de persistencia con Sqlite en memoria.

**Evidencia:** rama `feature/ef-context` (OD2-33); `FarmeORTContext`, migración `Initial` en `src/FarmeORT.DataAccess/Migrations/`, `AddDbContext` en `Program.cs`, connection string `FarmeORT` en `appsettings.json`, constructores privados en `Session`, `Registration` y `PlayerSkill`; test `FarmeORTContextTests`; `database update` aplicado contra LocalDB.

**Propuesto por IA:** sí. Claude Code propuso enums como texto, el token como clave, ids identity, los constructores privados con propiedades sombra, las reglas de borrado y diferir las entidades de batallas a OD2-36.

**Aceptado/Rechazado:** aceptado por Manuel; Ciapessoni aprobó el PR #12. Las entidades de batallas no se mapearon en OD2-36 como se preveía, sino en OD2-35 y OD2-73, cuando su dominio ya existía (entrada del 2026-10-06 "Torneos y batallas con EF Core").

---

## 2026-10-04 — Consulta pública de torneos: autenticación opcional, filtros, detalle y caché

**Problema:** 1.3 (OD2-25) pide listar torneos con filtros (estado, rango de fechas, nombre, skill obligatoria) y ver el detalle de uno en una sola llamada, para todos los roles incluido el anónimo. El anónimo no ve Cancelados y, según el foro (10/09), cualquier usuario autenticado sí. Había que decidir cómo distingue el endpoint a un anónimo de un autenticado, qué pasa con un token inválido, qué significa "rango de fechas", qué jugadores muestra el detalle (el foro todavía no respondió si "jugadores aceptados" incluye a los Eliminados, pregunta del 02/10), dónde se arma la respuesta y qué cabecera de caché lleva.

**Alternativas:**
1. Anónimo vs autenticado: dos endpoints (uno público y otro autenticado), leer el header a mano en el controller, o un modo opcional del `AuthenticationFilter` existente.
2. Token inválido en un GET público: 401 o degradarlo en silencio a anónimo.
3. Rango de fechas: torneos contenidos en `[from, to]` o torneos que se superponen con el rango.
4. Jugadores del detalle: solo Aceptados (lectura literal) o Aceptados y Eliminados con su estado.
5. Armado del detalle: el controller junta torneo, organizador y skills, o el servicio devuelve un objeto ya compuesto.
6. Caché: sin cabecera, `max-age` corto con `Vary: Authorization`, o `no-store`.

**Decisión y justificación:**
- **Modo opcional del filtro (1):** `[AuthenticationFilter(optional: true)]`. Sin header, el request sigue como anónimo; con header, valida igual que siempre. Un solo endpoint por recurso, sin lógica de auth en el controller (que solo lee el usuario de `HttpContext.Items`, `null` si es anónimo) y sin duplicar el filtro.
- **401 (2):** un token que no sirve es un error del cliente; tratarlo como anónimo le ocultaría los Cancelados sin avisar que su sesión está rota. Es consistente con el resto de la API.
- **Superposición (3):** entra todo torneo con `fin >= from` e `inicio <= to` ("qué torneos hay en octubre"); `from > to` es un request mal formado y da 400.
- **Aceptados y Eliminados con su estado (4):** sin los Eliminados no se puede dibujar quién jugó las rondas ya resueltas, que es el objetivo del detalle. Los Cancelados quedan afuera. Si el docente responde "solo Aceptados", es un filtro en `TournamentService.PlayersInBracket`.
- **El servicio compone (5):** `GetAll` devuelve `TournamentSummary` (torneo + organizador, porque la salida pide el nombre del Organizador) y `GetDetail` devuelve `TournamentDetail` (además skills obligatorias y jugadores). Los records viven en `IBusinessLogic` y los DTOs de `Models` solo los traducen; el controller no junta nada (criterio del ticket). `rounds` va vacío hasta 2.5.
- **Visibilidad en el servicio:** el anónimo no ve Cancelados en el listado (parte del predicado) y su detalle da 404 `TournamentNotFound` con el mismo mensaje que un id inexistente, para no revelar que existe.
- **Filtros como `Expression`** que el repositorio aplica (`ITournamentRepository.GetAll(predicate)`), igual que skills y usuarios: con EF Core se traducen a SQL. Nombre con `ToUpper().Contains` (contiene, sin distinguir mayúsculas). Un test arma el predicado contra Sqlite y genera el SQL de SQL Server.
- **`Cache-Control: no-store` (6):** la respuesta depende de quién pregunta (un caché compartido podría servirle a un anónimo lo que vio un administrador) y cambia con cada batalla; `max-age` daría cuadros viejos.

**Conceptos del curso:** REST (un recurso, filtros como query string, 400 vs 404), autenticación por filtros de ASP.NET (`TypeFilterAttribute` con argumentos), separación servicio/DTO, LINQ to Entities con expresiones traducibles, caché HTTP, TDD (un test por commit rojo).

**Evidencia:** rama `feature/consulta-torneos` (OD2-25); `TournamentService.GetAll`/`GetDetail`, `TournamentFilter`, `TournamentSummary`, `TournamentDetail`, `TournamentSummaryResponse`, `TournamentDetailResponse`, `TournamentPlayerResponse`, `AuthenticationFilter(optional)`, `ITournamentRepository.GetAll(predicate)`; tests `TournamentQueryTests`, `TournamentQueryTranslationTests`, `AuthenticationFilterTests`, `TournamentsControllerTests`, `TournamentIntegrationTests`; subcarpeta "Consulta publica (GET con filtros y detalle)" de la carpeta `tournaments` de Postman (newman sin fallas, dos corridas seguidas).

**Propuesto por IA:** sí. Claude Code propuso el modo opcional del filtro, el 401 ante token inválido, la superposición de fechas, incluir Eliminados, los records compuestos en el servicio y `no-store`.

**Aceptado/Rechazado:** Manuel eligió las cuatro opciones recomendadas (inscriptos, token inválido, rango de fechas y caché) antes de implementar.

---

## 2026-10-04 — Inscripción a torneos: reglas en el agregado `Tournament`, cancelación con `PATCH` y reinscripción como inscripción nueva

**Problema:** 1.5 (OD2-26) pide que un Jugador se inscriba a un torneo (queda Aceptada) y pueda cancelar su inscripción, rechazando con motivo si el torneo no está Abierto, si ya tiene una Aceptada, si le falta alguna skill obligatoria en el repertorio o si el cupo está lleno; cancelar solo la propia y solo con el torneo Abierto. Había que decidir dónde viven esas reglas, si las inscripciones necesitan un repositorio propio, cómo se cancela por la API (el ticket decía `DELETE`), qué pasa al reinscribirse después de cancelar y en qué orden se valida. Un primer intento en `feature/1.5/InscripcionATorneo` no compilaba (constructor de `Registration` comentado), agregaba un `IRegistrationRepository` paralelo y tenía todos los tests en un solo commit, sin evidencia TDD.

**Alternativas:**
1. Reglas en un servicio con un `IRegistrationRepository` propio, o como métodos del agregado `Tournament` (`Register`, `CancelRegistration`) guardados con `ITournamentRepository`.
2. Cancelación: `DELETE /tournaments/{id}/registrations/{registrationId}` (borra o marca), o `PATCH` del recurso con `{ "status": "Cancelled" }`.
3. Reinscribirse después de cancelar: reactivar la inscripción Cancelada (200) o crear una nueva (201).
4. Chequeo del repertorio: el dominio recibe los ids de skills declaradas del jugador, o el servicio consulta skill por skill.

**Decisión y justificación:**
- **Agregado `Tournament` (1).** Las inscripciones ya son parte del torneo (`Tournament.Registrations`, en cascada en EF), y el cupo, "ya inscripto" y "torneo Abierto" son reglas que relacionan al torneo con todas sus inscripciones: van en la entidad, testeables sin mocks. Un repositorio aparte guardaría lo mismo por dos caminos y podría dejarlos desincronizados. `RegistrationService` solo busca el torneo, le pasa el repertorio y lo guarda. `Registration.Id` pasa de propiedad sombra a pública porque ahora la API lo expone; el modelo de EF no cambia (verificado con `has-pending-model-changes`), y el repositorio en memoria numera las inscripciones nuevas al guardar, como la identity.
- **`PATCH` (2).** Misma convención que skills y torneos (entradas del 2026-09-17 y 2026-10-03): cancelar es un cambio de estado, la inscripción se conserva como historia (cuenta para el ranking por torneo y para 1.6). Pasar a otro estado da 400; `Eliminated` lo pone el fallo de una batalla (1.9).
- **Inscripción nueva (3).** Cada inscripción es un hecho con su estado; reactivar la vieja borraría que existió una cancelación. Solo una Aceptada bloquea reinscribirse.
- **Ids declarados (4).** `Tournament.Register(player, declaredSkillIds)` calcula las faltantes y el 409 `MandatorySkillsNotDeclared` lista sus ids; así todas las reglas quedan en un único método del dominio, con un orden fijo.
- **Orden y códigos.** Inscribirse: torneo inexistente (404), no Abierto (409 `TournamentNotOpen`), ya inscripto (409 `PlayerAlreadyRegistered`), faltan obligatorias (409 `MandatorySkillsNotDeclared`), cupo lleno (409 `TournamentCapacityReached`; las Canceladas no ocupan cupo). Cancelar: estado distinto de `Cancelled` o ausente (400), torneo o inscripción inexistentes (404), inscripción ajena (403 `NotRegistrationOwner`), torneo no Abierto (409), inscripción no Aceptada (409 `RegistrationCannotBeCancelled`, regla en `Registration.Cancel()`). Solo el rol Jugador llega al controller (`[AuthorizationFilter(Role.Player)]`, foro 07/09).

**Conceptos del curso:** agregados y reglas en el dominio, REST (sub-recursos, `PATCH` para cambios de estado), frontera 400/403/404/409, inyección por interfaz (`IRegistrationService`, `ITournamentRepository`, `IPlayerSkillRepository`), TDD (un test por commit rojo, 44 commits rojo/verde/refactor).

**Evidencia:** rama `feature/inscripcion` (OD2-26); `Tournament.Register`/`CancelRegistration`, `Registration.Cancel`, `RegistrationService`, `RegistrationsController`, `RegistrationResponse`, `SetRegistrationStatusRequest`, seis excepciones nuevas; tests `TournamentRegistrationTests`, `RegistrationServiceTests`, `InMemoryTournamentRepositoryTests`, `RegistrationsControllerTests`, `RegistrationIntegrationTests`; carpeta `registrations` de Postman (30 requests, 48 aserciones, newman sin fallas en dos corridas seguidas). Cobertura: `Tournament`, `RegistrationService`, controller y DTOs al 100 %. Diagramas de secuencia de inscribirse y cancelar en `docs/diagramas/secuencia-inscripcion.asta` (exportados a `secuencia-inscripcion-inscribirse.png` y `secuencia-inscripcion-cancelar.png`), con cada regla como fragmento `break` y su código HTTP.

**Propuesto por IA:** sí. Claude Code propuso descartar el repositorio paralelo y llevar las reglas al agregado, `PATCH` en lugar del `DELETE` del ticket, la inscripción nueva al reinscribirse y el orden de validaciones; de la rama anterior se conservaron los nombres de excepciones y los escenarios de test.

**Aceptado/Rechazado:** aceptado por Manuel; Rodríguez y Ciapessoni aprobaron el PR #17.

---

## 2026-10-05 — Skills con EF Core: filtro por nombre traducible y repositorios de batallas diferidos

**Problema:** OD2-36 pide reemplazar los repositorios en memoria de la rebanada C por repositorios EF. Al correr la carpeta `skills` de Postman contra SQL Server, los filtros por nombre daban 500 porque EF Core no traduce `string.Contains(valor, StringComparison.OrdinalIgnoreCase)`. Además, `Round`, `Battle`, `BattleParticipant` y `BattleTurn` todavía no existen en el dominio.

**Alternativas:**
1. Filtro por nombre: `Contains(valor)` y depender de la collation case-insensitive de SQL Server, o `ToUpper()` de los dos lados.
2. Batallas: crear las entidades y su mapeo ahora o hacerlo en las historias que las crean (2.5 rondas, 1.8 lanzar skill).

**Decisión y justificación:**
- **`ToUpper()` de los dos lados (1).** EF lo traduce a `UPPER(...) LIKE`, y el resultado no depende de la collation: da lo mismo en SQL Server, en Sqlite (case-sensitive, el de los tests) y en el repositorio en memoria. Es el mismo criterio que ya usan `UserRepository` y `SkillRepository.ExistsByCode`.
- **Batallas en sus historias (2)**, siguiendo la entrada del 2026-10-03: el dominio de batallas se diseña con TDD en 2.5 y 1.8, y después OD2-73 agrega su mapeo, su migración y el repositorio EF. `IBattleRepository` sigue en memoria hasta entonces.
- `SkillRepository` y `PlayerSkillRepository` se registran como Scoped (un contexto por request). Los tests de integración los reemplazan por los en memoria, igual que a usuarios y sesiones.

**Conceptos del curso:** ORM y traducción de expresiones LINQ a SQL, inyección por interfaz (cambiar la implementación solo en `Program.cs`), tests de persistencia con Sqlite en memoria, TDD.

**Evidencia:** rama `feature/ef-repos-batallas` (OD2-36); `SkillRepository` y `SkillRepositoryTests` (4 ciclos rojo/verde), `SkillService.MatchesFilter`, registros en `Program.cs` e `InMemoryApiFactory`; carpetas `skills`, `players`, `tournaments` y `registrations` de Postman sin fallas contra SQL Server LocalDB.

**Propuesto por IA:** sí. Claude Code propuso `ToUpper()` en el filtro y diferir los repositorios de batallas a las historias que crean esas entidades.

**Aceptado/Rechazado:** aceptado por Manuel; Ciapessoni aprobó el PR #18.

---

## 2026-10-06 — Generación de rondas y finalización: estrategia de emparejamiento e invariantes en `Tournament`

**Problema:** 2.5 exige que el Organizador genere las rondas de su torneo y lo finalice proclamando al campeón. La primera ronda solo puede generarse cuando el torneo está Abierto y las inscripciones Aceptadas completan exactamente el cupo; las siguientes requieren que no queden batallas sin resolver. También había que decidir cómo emparejar jugadores, quién comienza cada batalla, dónde viven las invariantes de las rondas y si finalizar el torneo debía ser una operación separada o reutilizar el `PATCH` de estado definido para la cancelación.

**Alternativas:**
1. Emparejamiento implementado directamente en `RoundService`, o encapsulado detrás de una estrategia `IPairingStrategy`.
2. Ante ELO iguales, mantener el orden de entrada, ordenar por identificador o desempatar al azar.
3. Elegir al jugador inicial dentro del servicio de rondas, o delegarlo a una fábrica de batallas.
4. Finalización mediante un endpoint de acción (`POST /tournaments/{id}/finish`) o mediante el mismo `PATCH /tournaments/{id}` usado para las transiciones de estado.
5. Reglas de cupo, propiedad, rondas sin resolver y supervivientes en los servicios, o centralizadas en el agregado `Tournament`.

**Decisión y justificación:**
- **Emparejamiento mediante Strategy (1).** `IPairingStrategy` desacopla la regla de emparejamiento de la generación de rondas. La implementación utilizada ordena por ELO descendente y, ante empate, por `Player.Id` ascendente para obtener un orden estable; luego enfrenta extremos: primero contra último, segundo contra penúltimo, etc. Esto deja abierta la posibilidad de cambiar la estrategia sin modificar `RoundService`.
- **Desempate determinístico para ordenar (2).** El `Id` solo rompe empates en el orden del pairing. No introduce azar en la formación de las parejas y permite repetir los tests con el mismo resultado.
- **Inicio de batalla mediante `BattleFactory` (3).** Empieza quien tenga mayor ELO al crear la batalla. Si ambos tienen el mismo ELO se utiliza `IRandomChoice`, inyectable y testeable, y la elección queda registrada mediante `PlaysFirst`. El azar queda aislado de la estrategia de pairing.
- **Primera ronda atómica.** Solo se genera con el torneo `Open` y `AcceptedRegistrationsCount == Capacity`. La creación de las batallas y el cambio a `InProgress` se realizan como una única transición del agregado: si alguna validación falla, el torneo no queda iniciado parcialmente.
- **Rondas posteriores.** Solo se generan con el torneo `InProgress` y sin batallas `Pending` ni `InArbitration`. Participan las inscripciones que continúan `Accepted`; las `Eliminated` y `Cancelled` no vuelven a entrar al cuadro. Si queda un único participante Aceptado, no se intenta crear una ronda vacía: se responde 409 indicando que corresponde finalizar el torneo.
- **Invariantes en el dominio (5).** `Tournament` centraliza conceptos compartidos como `EnsureOrganizedBy`, `IsFull`, detección de batallas sin resolver y la incorporación consecutiva de rondas. La unicidad de participantes dentro de una ronda también se protege en el dominio, de forma que una estrategia defectuosa no pueda agregar al mismo jugador a dos batallas de la ronda.
- **Un solo camino de finalización (4).** Finalizar reutiliza `PATCH /tournaments/{id}` con `{ "status": "Finished" }`, igual que la cancelación usa `{ "status": "Cancelled" }`. Se eliminó un camino duplicado `RoundService.Finish`: la operación real pasa por `TournamentService.SetStatus(..., actor)` y delega las invariantes en `Tournament.Finish()`.
- **Autorización de las transiciones.** El Administrador puede cancelar pero no finalizar; únicamente el Organizador dueño puede finalizar su torneo. Se eliminó la sobrecarga pública de `SetStatus` que no recibía al actor, para que ninguna transición pueda saltarse la validación de rol o propiedad.
- **Campeón.** Para finalizar, el torneo debe estar `InProgress`, no puede haber batallas sin resolver y debe existir exactamente una inscripción `Accepted`. Ese jugador pasa a `ChampionId` y el torneo a `Finished`. Las inscripciones `Eliminated` y `Cancelled` quedan como historia.
- Los identificadores de `Round` y `Battle` se asignan también en el repositorio en memoria, reproduciendo el comportamiento de las identities de persistencia y evitando devolver recursos con `id = 0` desde la API.
- No se agregó una validación global entre torneos que impida que un jugador tenga simultáneamente una batalla abierta en dos torneos distintos: durante esta historia se garantizó la unicidad dentro del cuadro generado y se dejó la restricción global fuera de alcance por no estar definida de forma inequívoca en el ticket.

**Conceptos del curso:** Strategy y principio abierto/cerrado (`IPairingStrategy`), inversión de dependencias (`IRandomChoice`), agregados e invariantes (`Tournament` como raíz de rondas y batallas), modelo de dominio rico, REST (`POST` para crear rondas y `PATCH` para una transición de estado), autorización por recurso, TDD.

**Evidencia:** rama `feature/rondas` (OD2-29). `EloPairingStrategy`, `BattleFactory`, `RoundService`, `Tournament.Start`, `Tournament.AddRound` y `Tournament.Finish`; endpoints de generación de rondas y finalización; tests de pairing con 4 y 8 jugadores, elección del jugador inicial, generación de primera y posteriores rondas, rechazos por estado/cupo/batallas sin resolver, finalización y autorización. Durante la revisión del PR se agregó la asignación estable de ids de `Round`/`Battle`, se eliminó el camino duplicado de finalización y la sobrecarga de `SetStatus` sin actor, y se centralizaron en `Tournament` las reglas compartidas. La verificación final pasó la suite completa, Release build y formato. Diagramas de secuencia en `docs/diagramas/secuencia-rondas.asta` (exportados a `secuencia-rondas-generar.png`, `-addround.png` y `-finalizar.png`, 2026-10-07): la generación muestra las dos ramas (`Start` para la primera ronda, `AddRound` para las siguientes) con un `ref` al detalle de `Tournament.AddRound`, donde se ve que `RoundService.CreateBattles` es un iterador diferido (`yield return`) cuyas validaciones corren recién cuando el constructor de `Round` lo recorre; la finalización muestra cada rechazo de `Tournament.Finish` como fragmento `break` con su código HTTP.

**Propuesto por IA:** sí. Ciapessoni desarrolló la historia con apoyo de Codex en el análisis de la letra y del estado previo del repositorio, diseño de `IPairingStrategy`/`BattleFactory`, ciclos TDD y resolución de las observaciones del review.

**Aceptado/Rechazado:** aceptado. Las observaciones del review se incorporaron antes del merge.

---

## 2026-10-06 — Lanzar una skill: las reglas del turno viven en `Battle`

**Problema:** 1.8 exige rechazar el lanzamiento, indicando el motivo, cuando la batalla no está Pendiente, cuando no es el turno de quien invoca, cuando el jugador no participa o cuando la skill incumple una regla (repertorio, repetida, obligatorias). Hay que decidir dónde viven esas reglas, cómo llega la batalla al servicio (las batallas son parte del agregado `Tournament`, dentro de sus rondas) y cómo se garantiza que cada jugador lance todas las obligatorias del torneo.

**Alternativas:**
1. Reglas en `BattleService` (el servicio consulta estado, turnos y repertorio) o en la entidad, con un método `Battle.Cast(...)` que recibe lo que no conoce: el repertorio del jugador y las obligatorias del torneo.
2. Obligatorias: validar al final (que el jugador las haya lanzado todas) o forzarlas a medida que se juega.
3. Buscar la batalla: un `IBattleRepository.GetById` propio o `ITournamentRepository.GetByBattleId`, que devuelve el agregado que la contiene.
4. Jugador que no participa: 409 como el resto de los rechazos de 1.8 o 403 como recurso ajeno.

**Decisión y justificación:**
- **Reglas en la entidad (1).** `Battle.Cast(playerId, skillId, repertoire, mandatorySkillIds)` valida en el orden de la letra y recién después registra el `BattleTurn`, pasa el turno al rival y, en el 8.º, cambia a InArbitration. Un rechazo no deja la batalla a medias, y cada regla se prueba con un test de dominio sin mocks. El servicio solo busca la batalla, carga el repertorio (`IPlayerSkillRepository`) y las obligatorias del torneo, y guarda.
- **Obligatorias forzadas (2)**, como dice la letra: si al jugador le quedan tantas obligatorias pendientes como turnos propios, cualquier otra skill se rechaza con `MandatorySkillRequired`. Validar al final no sirve: el 8.º turno ya no se puede deshacer.
- **`GetByBattleId` (3).** La batalla no se guarda sola: es parte de `Tournament`, que es quien tiene las obligatorias y quien se persiste con `Update`. Un repositorio de batallas aparte duplicaría el agregado; `IBattleRepository` queda para la consulta de batallas (1.7) y su versión EF (OD2-73).
- **403 `NotBattleParticipant` (4)**, siguiendo la regla de toda la API: 403 por rol insuficiente o recurso ajeno, 409 por choque con el estado. Se valida antes que el turno para que un ajeno no reciba `NotYourTurn`.
- "No puede repetirse" es por jugador (foro, 18/09): el rival sí puede lanzar la misma skill. La letra no menciona skills inactivas en 1.8, así que no se agrega esa regla.
- La respuesta es la salida que pide la letra: `turnNumber`, `battleStatus` y `nextPlayerId` (null al pasar a InArbitration), más `playerId` y `skillId`.

**Conceptos del curso:** modelo de dominio rico vs. anémico, agregados y consistencia (`Tournament` como raíz de rondas y batallas), Information Expert (GRASP), inyección por interfaz, TDD.

**Evidencia:** rama `feature/lanzar-skill` (OD2-30): `Battle.Cast`, `BattleTurn`, `BattleService`, `BattlesController`, `CastSkillRequest`, `TurnResponse`; `BattleCastTests` (8 ciclos rojo/verde), `BattleServiceTests` (3 ciclos), `BattlesControllerTests` (2 ciclos), cobertura 100 % de líneas y ramas en esas clases; carpeta `battles` de Postman (batalla completa de 8 turnos y cada rechazo, 90 aserciones con newman). Diagrama de secuencia en `docs/diagramas/secuencia-lanzar-skill.asta` (exportado a `secuencia-lanzar-skill.png`): cada regla de `Battle.Cast` es un fragmento `break` con su código HTTP, y el paso a InArbitration es un `opt` después de registrar el turno. El 2026-10-07 se quitó del diagrama el paso `CurrentParticipant = rival`: desde el refactor que preparó las batallas para EF, el turno actual se deriva de la cantidad de turnos lanzados y no se asigna.

**Propuesto por IA:** sí. Claude Code propuso la firma de `Battle.Cast`, `GetByBattleId` en el repositorio de torneos y el 403 para el no participante.

**Aceptado/Rechazado:** aceptado por Manuel; Ciapessoni aprobó el PR #20.

---

## 2026-10-06 — Fallar una batalla: `Battle.Resolve` recibe el cálculo de ELO y las ganadas/perdidas se derivan de las batallas

**Problema:** 1.9 exige que el organizador del torneo falle una batalla Pendiente (abandono) o En arbitraje, con un comentario de 10 a 500 caracteres, y que eso actualice el ELO de ambos jugadores, finalice la batalla y elimine la inscripción del perdedor. 1.10 exige que el servicio que finaliza la batalla reciba el cálculo de ELO inyectado (`IEloCalculator`), para agregar reglas sin tocar ese código. Hay que decidir dónde viven las reglas del fallo, cómo llega el cálculo de ELO si las reglas están en el dominio, y dónde viven los contadores de batallas ganadas y perdidas que muestra el ranking (2.6).

**Alternativas:**
1. Reglas del fallo en `BattleService` o en la entidad, con un método `Battle.Resolve(...)` como `Battle.Cast` en 1.8.
2. Cálculo de ELO con las reglas en la entidad: que `Domain` dependa de `IEloCalculator`, que el servicio calcule y le pase a la batalla los ELO nuevos ya calculados, o que la batalla reciba la función de cálculo (`Func<int, int, (int, int)>`) y el servicio le pase `IEloCalculator.Calculate`.
3. Ganadas y perdidas: contadores `Wins`/`Losses` en `User`, persistidos con una migración, o derivados de las batallas Finished (el ganador está en `Battle.Winner`, el perdedor es el otro participante).
4. Ganador que no participa de la batalla: 400 o 409.

**Decisión y justificación:**
- **Reglas en la entidad (1)**, con el mismo criterio que 1.8: `Battle.Resolve(winnerId, comment, calculateElo)` valida primero el estado, después el comentario y después el ganador, y recién entonces aplica los efectos. Un rechazo no deja la batalla a medias, y cada regla tiene su test de dominio sin mocks.
- **Función de cálculo (2).** `IEloCalculator` vive en `IBusinessLogic`, y que `Domain` lo referencie rompería la dirección de dependencias. Calcular en el servicio y pasar los resultados obligaría al servicio a averiguar quién perdió antes de que la batalla valide al ganador, duplicando esa regla. Con la función, la batalla decide ganador y perdedor y pide el cálculo con los ELO previos de ambos; `BattleService` recibe `IEloCalculator` inyectado y le pasa `elo.Calculate`. El punto de extensión de 1.10 se mantiene: una regla nueva es una clase nueva registrada en `Program.cs`, sin tocar `Resolve`. `BattleParticipant` guarda `EloAfter` junto al `EloBefore` que ya tenía, para el detalle de la batalla (1.7).
- **Ganadas y perdidas derivadas (3).** Guardarlas en `User` duplica lo que ya dicen las batallas, puede desincronizarse y no alcanza para el ranking por torneo, que necesita contar por torneo de todos modos. La especificación del ranking (3.14) ya lo plantea como una vista calculada a partir de usuarios y batallas. Además evita tocar `User` (clase de Ciapessoni) y agregar una migración a dos días de la entrega. Lo que 1.9 persiste es lo que el ranking necesita: el ganador y el estado Finished de la batalla.
- **409 `WinnerNotAParticipant` (4).** El request está bien formado (winnerId es un entero válido), pero choca con el estado del sistema: ese jugador no juega esta batalla. Es la frontera 400/409 de toda la API. Un `winnerId` faltante, nulo o de otro tipo sí es 400, lo rechaza el DTO porque el dominio no puede distinguir un id ausente.
- **Persistencia.** El servicio valida que quien falla organice el torneo (403 `NotTournamentOrganizer`, con el `EnsureOrganizedBy` de `Tournament`), llama a `Resolve`, persiste los dos jugadores con `IUserRepository.Update` (el ELO vive en `User`, que está en EF Core) y guarda el torneo. Si `Resolve` rechaza el fallo, no se persiste nada.
- **Abandono:** se falla una batalla Pending igual que una InArbitration (foro, 18/09). Fallar una Finished o Cancelled da 409 `BattleNotResolvable`.

**Conceptos del curso:** modelo de dominio rico, agregados (`Tournament` como raíz de rondas y batallas), inversión de dependencias, Strategy (`IEloCalculator`) y principio abierto/cerrado, datos derivados frente a datos redundantes, TDD con mocks (Moq) en la capa de servicio.

**Evidencia:** rama `feature/fallar-batalla` (OD2-31): `Battle.Resolve`, `BattleParticipant.EloAfter`, `BattleService.Resolve`, `BattlesController.Resolve`, `ResolveBattleRequest`, `VerdictResponse`, `VerdictParticipantResponse`, `BattleNotResolvableException`, `WinnerNotAParticipantException`. Tests: `BattleVerdictTests` (7 ciclos rojo/verde y un refactor), `BattleServiceTests` (3 ciclos con `IEloCalculator` mockeado, verificando que se llama con los ELO previos y que se persisten ambos jugadores), `BattlesControllerTests` (2 ciclos) y `BattleVerdictIntegrationTests` (fallo exitoso, rechazos 401/403/404/409/400 y segundo fallo). Cobertura del 100 % de líneas y ramas en esas clases. Carpeta `battles/04 Fallo de la batalla` de Postman: 20 requests con el fallo, el abandono y cada rechazo; la carpeta `battles` completa pasa con newman (128 aserciones). Diagrama de secuencia en `docs/diagramas/secuencia-fallar-batalla.asta` (exportado a `secuencia-fallar-batalla.png`): cada rechazo es un fragmento `break` con su código HTTP (el de `ToWinnerId`, el de `GetByBattleId`, el de `EnsureOrganizedBy` y los tres de `Battle.Resolve`), los efectos (`Calculate`, `UpdateElo` de ambos, `Eliminate` del perdedor y el cambio de estado) van después de todas las validaciones, y la persistencia de los jugadores es un `loop` en el servicio.

**Propuesto por IA:** sí. Claude Code propuso pasar el cálculo como función a `Battle.Resolve`, derivar las ganadas y perdidas de las batallas y el 409 para el ganador que no participa.

**Aceptado/Rechazado:** Manuel aceptó derivar las ganadas y perdidas de las batallas en lugar de guardarlas en `User`, y también la función de cálculo en `Battle.Resolve` y el 409 `WinnerNotAParticipant`; Ciapessoni aprobó el PR #21. Después, `EloBefore` pasó a tomarse al fallar y no al crear la batalla (entrada del 2026-10-07 "Reglas de la letra que faltaban").

---

## 2026-10-06 — Ranking de jugadores: vista calculada, filtro por torneo como pertenencia y estadísticas en una pasada

**Problema:** 2.6 pide un ranking por ELO descendente con posición, nickname, ELO actual, batallas ganadas y perdidas, para todos los roles incluido el anónimo, con la cantidad a mostrar (10 por defecto) y opcionalmente un torneo. La letra no dice qué significa "por torneo" (¿quiénes aparecen? ¿qué batallas cuentan?), cómo se desempatan dos jugadores con el mismo ELO, ni de dónde salen ganadas y perdidas, que `User` no guarda.

**Alternativas:**
1. Ganadas y perdidas: contadores en `User` actualizados al fallar cada batalla, o derivarlas de las batallas Finished.
2. Filtro por torneo: que filtre solo qué jugadores aparecen (sus inscriptos, con ELO y estadísticas globales), o que además cuente solo las batallas de ese torneo.
3. Quiénes son inscriptos: solo inscripciones Accepted, o cualquier inscripción histórica (también Cancelled y Eliminated).
4. Cálculo de estadísticas: una consulta por jugador del ranking, o una sola pasada por las batallas para todos los jugadores del top.

**Decisión y justificación:**
- **Derivadas de las batallas (1)**, como ya se decidió en 1.9 (entrada anterior): una batalla Finished cuenta como victoria para su ganador y como derrota para el otro participante; Pending, InArbitration y Cancelled no cuentan. No se duplica estado en `User` ni hace falta una migración.
- **Pertenencia (2).** `tournamentId` decide quiénes aparecen; el ELO es uno solo por jugador (no hay ELO por torneo) y mezclarlo con estadísticas parciales daría una fila incoherente. Las ganadas y perdidas siguen siendo globales.
- **Inscripción histórica (3).** Un jugador eliminado o que canceló sigue siendo parte de la historia del torneo; por eso cancelar es `PATCH` y no `DELETE` (entrada del 2026-10-04). Varias inscripciones del mismo jugador dan una sola fila. **Corregido el 2026-10-07:** la aclaración del foro del 18/09 deja afuera a la inscripción Cancelada (entran Accepted y Eliminated); ver la entrada "Reglas de la letra que faltaban" de ese día.
- **Una pasada (4).** `IRankingStatisticsProvider.GetByPlayerIds` recorre las batallas una vez y devuelve las estadísticas de todo el top; con una consulta por jugador, un `top` grande recorría todas las batallas una vez por jugador.
- Solo usuarios con rol actual Player y sin baja lógica. Empate de ELO: `Id` ascendente, para que el orden sea determinístico. `top` ≤ 0 es 400 (`Validation`); torneo inexistente, 404 (`TournamentNotFound`). Endpoint público, sin `AuthenticationFilter`.
- El filtro de jugadores se arma como expresión para `IUserRepository.GetAll`; `RankingQueryTranslationTests` verifica que EF Core lo traduce a SQL (Sqlite y SQL Server), igual que los filtros de usuarios y torneos.

**Conceptos del curso:** datos derivados frente a datos redundantes, inversión de dependencias (`IRankingStatisticsProvider` separa el ranking del recorrido de batallas), consultas traducibles con EF Core, TDD con mocks.

**Evidencia:** rama `feature/ranking` (OD2-21): `RankingService`, `RankingStatisticsProvider`, `RankingController`, `RankingResponse`. Tests: `RankingServiceTests`, `RankingStatisticsProviderTests`, `RankingControllerTests`, `RankingIntegrationTests` y `RankingQueryTranslationTests`. Postman: carpeta `ranking` (preparación con una batalla fallada, ranking global, `top`, por torneo, torneo inexistente y `top` inválido), verificada con newman.

**Propuesto por IA:** sí. Ciapessoni lo desarrolló con apoyo de Codex (análisis, diseño, TDD y revisión). En la revisión del PR, Claude Code propuso calcular las estadísticas en una sola pasada y agregar el test de traducción de la consulta.

**Aceptado/Rechazado:** aceptado por Ciapessoni. Se mantuvo el ranking como una vista calculada: las victorias y derrotas se derivan de las batallas `Finished`, `tournamentId` filtra qué jugadores pertenecen al ranking pero no convierte el ELO ni las estadísticas en valores por torneo, y los empates de ELO se resuelven por `Player.Id` para mantener un orden determinístico. La inclusión inicialmente considerada de inscripciones `Cancelled` fue posteriormente corregida según la aclaración del foro del 18/09: para el ranking por torneo se consideran únicamente `Accepted` y `Eliminated`.

---

## 2026-10-06 — Consulta de batallas: alcance por rol en el servicio y detalle armado desde el agregado `Tournament`

**Problema:** 1.7 pide consultar las batallas de un torneo (filtros por estado, ronda y jugador) y el detalle de una batalla con los jugadores, el estado, la secuencia de turnos (orden, jugador, skill y fecha), el fallo y el ELO ganado o perdido por cada jugador. El alcance depende del rol: el Jugador ve las propias, el Organizador las de sus torneos y el Administrador todas. `Battle` no sabe a qué torneo ni a qué ronda pertenece, y `BattleTurn` no guardaba la fecha del lanzamiento.

**Alternativas:**
1. Torneo y ronda en el detalle: agregar referencias inversas `Battle.Round`/`Round.Tournament`, o que el servicio los agregue al recorrer el agregado (`BattleDetail(TournamentId, Round, Battle)`).
2. Lo que no le corresponde al rol: en el listado, 403 o filtrar en silencio; en el detalle, 403 o 404.
3. ELO ganado o perdido: guardarlo en `BattleParticipant` o derivarlo de `EloAfter − EloBefore` en el DTO.
4. Fecha del turno: tomarla en el servicio y pasarla a `Battle.Cast`, o que `BattleTurn` la registre al crearse.

**Decisión y justificación:**
- **Detalle armado en el servicio (1).** `Tournament` es la raíz de rondas y batallas, y el servicio ya llega a la batalla a través de él (`GetByBattleId`). Las referencias inversas agregarían ciclos al modelo y a la futura configuración de EF Core (OD2-73) solo para leer dos números. `BattleDetail` vive en `IBusinessLogic`, igual que `TournamentDetail`, y sirve al listado y al detalle.
- **Jugador: el listado filtra, el detalle da 403 (2).** El listado de un jugador son "sus batallas del torneo": filtrar es la respuesta correcta y coincide con `/registrations` (1.6). Pedir por id una batalla ajena es un recurso ajeno, que en toda la API es 403 (`NotBattleParticipant`, la misma excepción de 1.8). No se usa 404 porque los ids son globales y no hay nada que ocultar. El Organizador de otro torneo recibe 403 `NotTournamentOrganizer` en los dos, con el `EnsureOrganizedBy` de `Tournament`, como en 1.9 y 2.5. Corregido el 2026-10-08: la letra dice "los torneos en los que participa", así que el Jugador ve todas las batallas de esos torneos y el 403 queda para quien no tiene inscripción (entrada "Revisión final contra la letra").
- **ELO derivado (3).** `BattleParticipant` ya guarda `EloBefore` y `EloAfter` (entrada de 1.9); `eloDelta` es una resta en `BattlePlayerResponse`, sin datos redundantes. Es null hasta el fallo.
- **`BattleTurn.CastAt` (4).** El turno es un hecho que nace en `Battle.Cast`; que registre su propia fecha (UTC) no cambia la firma de `Cast` ni de los servicios de 1.8. Al implementar la consulta las batallas seguían en memoria; OD2-73 persiste la fecha con la migración `PersistBattleTurnCastAt` (entrada siguiente).
- `tournamentId` faltante es 400 `Validation` en el servicio (lo exige la regla de 1.7, no el formato del request); un `status` desconocido lo rechaza el model binding con 400. Los endpoints solo piden autenticación: el alcance lo aplica el servicio para los tres roles.

**Conceptos del curso:** agregados (`Tournament` como raíz), DTO de detalle armado en la capa de negocio, datos derivados frente a datos redundantes, autorización por recurso (403) frente a filtrado del alcance, TDD con mocks.

**Evidencia:** rama `feature/consulta-batallas` (OD2-32): `BattleTurn.CastAt`, `BattleFilter`, `BattleDetail`, `BattleService.GetAll`/`GetDetail`, `BattlesController.GetAll`/`GetById`, `BattleSummaryResponse`, `BattleDetailResponse`, `BattlePlayerResponse`, `BattleTurnResponse`. Tests: `BattleCastTests` (1 ciclo), `BattleServiceTests` (10 ciclos rojo/verde, un refactor y 3 tests de cobertura: cada filtro y cada rol), `BattlesControllerTests` (2 ciclos) y `BattleQueryIntegrationTests` (listado y detalle por HTTP, rechazos 400/401/403/404). Cobertura del 100 % de líneas y ramas en las clases nuevas. Carpeta `battles/05 Consulta de batallas` de Postman: 18 requests con cada filtro, el alcance de cada rol y cada rechazo; la carpeta `battles` completa pasa con newman (164 aserciones).

**Propuesto por IA:** sí. Claude Code propuso armar `BattleDetail` en el servicio en lugar de referencias inversas, filtrar el listado del jugador y responder 403 en el detalle ajeno, derivar `eloDelta` y que `BattleTurn` registre su fecha.

**Aceptado/Rechazado:** Manuel aceptó las cinco propuestas; Ciapessoni aprobó el PR #24.

---

## 2026-10-06 — Torneos y batallas con EF Core: el agregado `Tournament` se persiste entero

**Problema:** OD2-73 pedía un `BattleRepository` EF para rondas, batallas, participantes y turnos, con los filtros de 1.7 resueltos ahí. Desde 1.8, sin embargo, las batallas son parte del agregado `Tournament` (entradas de 1.8 y 1.7): se guardan con `ITournamentRepository.Update` y se buscan con `GetByBattleId`, y `IBattleRepository` solo responde `HasUnresolvedBattles` para 2.1. Además, el repositorio de torneos seguía en memoria (OD2-35, sin asignar), así que mapear solo las batallas no las llevaba a la base. El dominio tampoco era materializable por EF: `Battle`, `Round`, `BattleParticipant` y `BattleTurn` reciben navegaciones por constructor y tienen colecciones de solo lectura, y `Battle.CurrentParticipant` era una referencia a uno de sus propios participantes.

**Alternativas:**
1. Alcance: OD2-73 tal como estaba (un repositorio de batallas aparte) o juntar OD2-35 y OD2-73 en un `TournamentRepository` EF que guarde el agregado completo.
2. Rondas de `Tournament`: pasar `GetRounds()` a una propiedad `Rounds` (y cambiar a todos sus llamadores) o mapear el campo privado `rounds` como navegación sin propiedad.
3. Turno actual: guardar `CurrentParticipant` como clave foránea a un participante (una referencia circular entre `Battle` y `BattleParticipant`) o derivarlo de los turnos lanzados.
4. Orden de los turnos al leer: confiar en el orden de inserción o cargarlos ordenados por `Number`.

**Decisión y justificación:**
- **El agregado entero con un repositorio (1).** Un repositorio de batallas aparte guardaría lo mismo que `Tournament` por dos caminos, lo que la entrada de 1.5 ya descartó para las inscripciones. `TournamentRepository` carga el torneo con inscripciones, rondas, batallas, participantes, turnos y ganador. `Update` guarda los cambios del grafo en un solo `SaveChanges`, así que una ronda nueva o un turno quedan en una transacción. En el fallo, `BattleService` llama antes a `IUserRepository.Update` por cada jugador; como los repositorios comparten el `FarmeORTContext` del request y los jugadores se cargan con el agregado, el primer `SaveChanges` ya guarda juntos, en una transacción, el ELO de ambos, la eliminación del perdedor y el estado de la batalla. `BattleRepository` mantiene solo `HasUnresolvedBattles`, que se traduce a una consulta. Los filtros de 1.7 siguen en el servicio, sobre el agregado ya cargado.
- **Navegación por el campo `rounds` (2).** `HasMany<Round>("rounds")` y `EF.Property` en los `Include` y en `GetByBattleId` evitan tocar `Tournament` (de Rodríguez) y a los llamadores de `GetRounds()`. El costo es que el nombre del campo queda como texto, en la constante `FarmeORTContext.RoundsField`.
- **Turno actual derivado (3).** Los turnos alternan desde quien abre: con una cantidad par de turnos juega el que tiene `PlaysFirst`. Calcularlo elimina un dato que podía quedar desincronizado y la referencia circular. El ganador sí se guarda (`WinnerParticipantId`), porque no se puede derivar. Se refactorizó con los 200 tests del dominio en verde.
- **Turnos ordenados al cargar (4).** La base no garantiza el orden de inserción: el `Include` filtrado `Turns.OrderBy(turn => turn.Number)` mantiene la secuencia que muestran 1.7 y 1.8.
- Para EF, el dominio suma constructores privados sin parámetros y colecciones con campo de respaldo (`participants`, `battles`), igual que `Registration`. Participantes y turnos no tienen identidad en el dominio: su clave es una propiedad sombra `Id`. Las claves foráneas al padre son requeridas y en cascada; las que apuntan a inscripciones, usuarios y skills son `Restrict`, para no abrir varios caminos de borrado en cascada en SQL Server.
- Los repositorios EF se registran como Scoped; `InMemoryApiFactory` los reemplaza por los en memoria en los tests de integración, igual que a los demás repositorios.

**Conceptos del curso:** agregados y consistencia (un repositorio por raíz), ORM y Code First (Fluent API, propiedades sombra, campos de respaldo, navegaciones sin propiedad, `Include` filtrado), datos derivados frente a datos redundantes, inyección por interfaz (la implementación cambia solo en `Program.cs`), tests de persistencia con Sqlite en memoria, TDD.

**Evidencia:** rama `feature/ef-repos-torneos-batallas` (OD2-35 y OD2-73); `TournamentRepository`, `BattleRepository`, el mapeo en `FarmeORTContext` y las migraciones `PersistRoundsAndBattles` y `PersistBattleTurnCastAt` (la segunda agrega la fecha de los turnos de 1.7, al integrar `develop`). Tests: `TournamentRepositoryTests` (8 ciclos rojo/verde: alta, actualización, código repetido, listado con filtro traducido, ronda con batallas, turnos ordenados, fallo con ELO y búsqueda por batalla, más un test de que `CastAt` se conserva al releer) y `BattleRepositoryTests` (1 ciclo), con 100 % de líneas y ramas en los dos repositorios. Contra SQL Server Express, las carpetas `sessions`, `players`, `users`, `skills`, `registrations`, `rounds`, `battles` y `ranking` de Postman pasan enteras con newman. En `tournaments` fallan dos requests por causas previas a este cambio: `pastDate` se calcula en UTC y después de las 21:00 coincide con la fecha local, y el listado responde 404 cuando el organizador de un torneo Cancelado tiene baja lógica (tarea aparte).

**Propuesto por IA:** sí. Claude Code detectó que el ticket contradecía el diseño del agregado y propuso juntar OD2-35 con OD2-73, mapear el campo `rounds` sin tocar `Tournament`, derivar el turno actual y ordenar los turnos al cargarlos.

**Aceptado/Rechazado:** Manuel aceptó todas las propuestas: juntar OD2-35 y OD2-73, mapear el campo `rounds` sin tocar `Tournament`, derivar el turno actual y ordenar los turnos al cargarlos.

---

## 2026-10-07 — Torneos de un organizador dado de baja y baja de jugadores con batallas abiertas

**Problema:** OD2-74 atribuía al `playerToken` de Postman las dos fallas de `tournaments` cuando antes se corría `users`. La causa era otra: `users` da de baja al organizador de un torneo Cancelado, y desde entonces `GET /tournaments` y `GET /tournaments/{id}` respondían 404 `UserNotFound` a cualquiera que viera ese torneo, porque `TournamentService` buscaba al organizador con `IUserRepository.GetById`, que oculta a los usuarios con baja lógica. Como 2.1 permite dar de baja a un organizador cuyos torneos están Cancelados o Finalizados, el listado público podía quedar roto para todos. OD2-75, por su parte, ya estaba resuelto en código por el `BattleRepository` EF (entrada anterior), pero Postman seguía salteando la baja con batalla sin resolver porque dependía del repositorio falso.

**Alternativas:**
1. Mostrar los torneos sin datos del organizador eliminado (nombre vacío o `null`).
2. Agregar navegación `Organizer` a `Tournament` y cargarla con el agregado.
3. Sumar `IUserRepository.GetByIdIncludingDeleted` y usarlo solo en las consultas de torneos.

**Decisión y justificación:** la 3. La baja lógica existe justamente para conservar la historia (ver 2.1), así que el torneo sigue mostrando quién lo organizó. La 2 tocaba el dominio y el mapeo de `Tournament` para un solo dato de lectura, y la 1 cambiaba el contrato de la respuesta. El alta de un torneo sigue usando `GetById`: no se puede asignar un organizador dado de baja. En Postman, la baja de un jugador con batalla Pendiente se prueba de verdad en la carpeta `rounds`, después de generar la primera ronda, y se quitó el request de `users` que dependía del repositorio falso.

**Conceptos del curso:** baja lógica, separación entre consultas y comandos en el repositorio, inyección por interfaz, TDD, pruebas de API con Postman y newman.

**Evidencia:** rama `fix/organizador-eliminado-y-batallas-sin-resolver` (OD2-74 y OD2-75). Tests: `TournamentQueryTests` (2 ciclos rojo/verde: listado y detalle con organizador eliminado), `UserRepositoryTests` e `InMemoryUserRepositoryTests` (búsqueda de un usuario dado de baja). Contra SQL Server Express, la colección completa de Postman pasa con newman (777 aserciones), y `tournaments` también pasa después de correr `users`.

**Propuesto por IA:** sí. Claude Code reprodujo la falla con newman, encontró que la causa no era el token sino la búsqueda del organizador y propuso la alternativa 3 y el caso de Postman en `rounds`.

**Aceptado/Rechazado:** Manuel aceptó la propuesta.

---

## 2026-10-07 — Hash seguro de contraseñas

**Problema:** las contraseñas se persistían en texto plano en `User.Password` y en `Users.Password nvarchar(25)`. El alta, la modificación, el bootstrap y el login dependían de esa representación. Una lectura de la base exponía las credenciales originales; cambiar únicamente el nombre del atributo no resolvía el problema.

**Alternativas:**
1. Mantener texto plano: descartado porque expone directamente las credenciales.
2. Aplicar un hash de propósito general directamente: descartado porque no aporta por sí solo el esquema de derivación, sal y formato versionado necesario para contraseñas.
3. Usar `PasswordHasher` de ASP.NET Core Identity detrás de una abstracción propia: elegida por su hashing salado y verificación encapsulada, sin acoplar dominio ni contratos HTTP a Identity.

**Decisión y justificación:**
- `PasswordPolicy` es la única fuente de las reglas del texto plano: entre 15 y 25 caracteres inclusive, al menos un `char.IsUpper`, un `char.IsLower`, un `char.IsDigit` y un `char.IsPunctuation` o `char.IsSymbol`. Se conservan los mensajes de `ValidationException`; no se recorta ni normaliza el texto y los espacios son significativos.
- `UserCreation` y `UserUpdate.Password` transportan el texto plano solo como entrada transitoria. Los DTOs no construyen un `User` con esa contraseña. `UserService` valida el texto mediante la política y llama a `IPasswordHasher.Hash` antes de almacenarlo en la entidad.
- `User` conserva únicamente `PasswordHash`, sin atributo `Password`. El constructor recibe el hash y no lo somete a reglas del texto plano, lo que permite materializarlo con EF. El hash es opaco para el dominio; el formato criptográfico corresponde al adaptador.
- `IPasswordHasher` pertenece al proyecto y `IdentityPasswordHasher` usa ASP.NET Core Identity. Se inyecta por interfaz. Hashes malformados fallan la autenticación sin filtrar excepciones de formato; `SuccessRehashNeeded` se acepta como verificación correcta. No se implementa rehash automático.
- Al modificar, `password` omitido o nulo conserva el hash exacto y no llama al hasher. Una contraseña nueva se valida y hashea una sola vez; cadena vacía sigue siendo inválida. Validaciones, unicidad, compromisos activos y hashing terminan antes de mutar el usuario guardado.
- El login compara mediante `Verify(textoPlano, hashGuardado)`, nunca mediante igualdad ni fallback a texto plano. Email desconocido, contraseña incorrecta o hash malformado producen 401 con «Credenciales inválidas.». Se crea la sesión solo después de verificar y se conserva el comportamiento de los tokens.
- `AdministratorBootstrap` delega en `IUserService.Create`; mantiene las cuentas, roles y credenciales iniciales, la idempotencia y las identidades existentes o dadas de baja. No implementa hashing propio.
- EF mapea `Users.PasswordHash` como `nvarchar(512) NOT NULL`. La nueva migración `20261007165114_StorePasswordHash` elimina `Password` y agrega `PasswordHash`; las migraciones históricas no se modifican. No convierte ni recupera las contraseñas antiguas. **Las bases académicas/de desarrollo son descartables y se reiniciarán y sembrarán después del merge**; aplicar solamente esta migración a datos antiguos no genera credenciales utilizables. Durante esta tarea no se reinició, eliminó ni migró ninguna base real.
- HTTP y Postman siguen recibiendo `password`. Las respuestas no exponen ni `password` ni `passwordHash`.

**Conceptos del curso:** separación de responsabilidades; inversión de dependencias e inyección por interfaz; almacenamiento seguro de credenciales; una fuente de verdad para la política; hashing de contraseñas salado y no reversible; persistencia y materialización independientes de la validación de entrada; TDD y atomicidad de las validaciones.

**Evidencia:** rama `fix/password-hashing`. El RED interrumpido `5216903` quedó GREEN al enmendar el checkpoint como `0024d7d`. Ciclos posteriores: actualización `c684439` → `23ab7b6`, login `1a46f02` → `50bc460`, bootstrap `b267971` → `a1ac981` y mapeo EF `26b10fe` → `9ce347f`.
- Suite completa con `dotnet test FarmeORT.slnx --settings .runsettings --collect:"XPlat Code Coverage"`: **881 tests correctos**, sin fallos ni omitidos (205 Domain, 303 BusinessLogic, 81 DataAccess y 292 WebApi).
- Cobertura combinada por archivo/línea: **1810/1813 líneas, 99,83 %**. `PasswordPolicy`, `IdentityPasswordHasher`, `UserService`, `SessionService` y `AdministratorBootstrap` tienen **100 % de líneas y ramas**; `User` tiene 100 % de líneas.
- Cobertura de persistencia: hash Identity de 84 caracteres, rechazo de ese mismo valor por la política de texto plano y recarga idéntica desde otro `DbContext`; columna requerida, nombre y máximo de 512. Cobertura de actualización: hash exacto al omitir contraseña, hasher no invocado, una invocación al cambiarla y estado intacto ante rechazos o fallo del hasher.
- HTTP: registro y alta administrativa permiten login con el texto original; cambiar la contraseña invalida el texto anterior y acepta el nuevo; omisión y nulo conservan el login y el hash. Se comprueba que no se serialicen credenciales.
- Newman 6.2.2: carpetas completas `sessions`, `players` y `users`, **95 requests y 215 aserciones, cero fallos**, contra Kestrel con los repositorios en memoria de integración. En la revisión del PR (Manuel, con Claude Code) se repitió contra SQL Server Express sobre una base nueva migrada hasta `StorePasswordHash`: la colección completa pasa con **454 requests y 1008 aserciones, cero fallos**, y `Users.PasswordHash` guarda hashes Identity de 84 caracteres, sin contraseñas en texto plano.
- `dotnet build FarmeORT.slnx -c Release`: correcto, **0 advertencias y 0 errores**. `dotnet format FarmeORT.slnx --verify-no-changes` y `git diff --check`: correctos.
- `dotnet ef migrations add StorePasswordHash`, `migrations has-pending-model-changes` (sin diferencias) y generación del script SQL desde `PersistBattleTurnCastAt`: correctos. El script confirma `PasswordHash nvarchar(512) NOT NULL`; se generó y revisó sin ejecutarlo contra una base.

**Propuesto por IA:** sí. Codex asistió en el diseño, los ciclos TDD, la continuación del GREEN interrumpido, la adaptación de fixtures, la migración, Postman y las verificaciones.

**Aceptado/Rechazado:** el equipo aprobó este cambio antes de implementarlo, incluida la decisión de reiniciar y sembrar las bases de desarrollo después del merge. Se aceptó Identity detrás de la abstracción propia; se rechazaron texto plano, hash general directo, compatibilidad dual y conversión perezosa durante el login.

---

## 2026-10-07 — Consulta de inscripciones (1.6): alcance por rol, filtros en memoria y controller dedicado

**Problema:** 1.6 exige `GET /registrations` con filtros opcionales (`tournamentId`, `status`, `from`, `to`) y alcance según el rol del que consulta: Jugador ve solo sus inscripciones, Organizador las de sus torneos y Administrador todas. Las inscripciones no tienen repositorio propio: cuelgan del agregado `Tournament.Registrations`.

**Alternativas:**
1. `IRegistrationRepository` con `GetAll(Expression<Func<Registration, bool>>)` para filtrar en SQL, como `ITournamentRepository`.
2. Reutilizar `ITournamentRepository.GetAll(Expression)` filtrando torneos, y aplicar el filtro de inscripción en memoria.
3. `ITournamentRepository.GetAll()` sin predicado + aplanar `Tournament.Registrations` y filtrar todo en memoria.

**Decisión y justificación:** opción 3, más simple y consistente con lo ya existente. La opción 1 duplicaría el repositorio (las inscripciones ya viven en el agregado y EF las carga con el torneo); la 2 no expresa el alcance de Jugador (es por inscripción, no por torneo) sin traer todo igual. `RegistrationService.GetAll` aplana con `SelectMany`, aplica `IsInScope(entry, viewer)` (switch por rol: Admin todo, Organizador `entry.Tournament.OrganizerId == viewer.Id`, Jugador `entry.Registration.Player.Id == viewer.Id`) y después `MatchesFilter` (`TournamentId`, `Status`, `From`/`To` sobre `entry.Registration.RegisteredAt`). `from > to` da `ValidationException` (400), igual que los filtros de torneos. Los filtros de query inválidos (`status=Foo`, fecha mal formada) los rechaza el model binding con el `InvalidModelStateResponseFactory` ya configurado; no hace falta código extra.

**Conceptos del curso:** TDD (ciclos rojo/verde por regla, un test por commit), agregados y navegación (`Tournament` → `Registrations` → `Player`), alcance por rol a nivel de consulta, records para filtros/resultados (`RegistrationFilter`, `RegistrationEntry`, `RegistrationQueryResponse`), repositorios detrás de interfaz.

**Evidencia:** rama de la historia: `RegistrationService.GetAll`, `RegistrationsQueryController` (`api/v1/registrations`, `[AuthenticationFilter]` + `[AuthorizationFilter(Role.Player, Role.Organizer, Role.Administrator)]`, `ResponseCache no-store`), `RegistrationQueryResponse` en `FarmeORT.Models/Registrations`, `RegistrationServiceTests` (10 ciclos), `RegistrationsQueryControllerTests` (2), `RegistrationQueryIntegrationTests` (7: 401 sin token, alcance por rol, 400 por binding, `from > to`, filtro por status). Tests verdes y `dotnet format --verify-no-changes` en verde.

**Infra (mismo día):** `dotnet format` reescribió los finales de línea de todo el repo (LF→CRLF) porque `.editorconfig` no fijaba `end_of_line`; se revirtió ese cambio masivo y se agregó `end_of_line = lf` a `.editorconfig` y `.gitattributes` para que no se repita.

**Alcance con tournamentId y respuestas 403/404:** con `tournamentId` el servicio valida que el torneo exista (de lo contrario 404 `TournamentNotFound`, igual criterio que en los torneos) y, para el rol Organizador, que sea suyo (de lo contrario 403 `NotTournamentOrganizer`, con `Tournament.EnsureOrganizedBy`, el mismo chequeo que usa la gestión de skills obligatorias). El rol Jugador no recibe 403: pedir un torneo ajeno simplemente no le devuelve inscripciones ajenas (su alcance es por inscripción, no por torneo); solo limita sus propias.

**`RegisteredAt` propio:** la fecha de inscripción la pone la propia `Registration` al crearse (valor por defecto `DateOnly.FromDateTime(DateTime.Today)`; desde el 2026-10-08 es `DateTime.UtcNow`, ver "Revisión final contra la letra"), con el setter público para tests y EF, igual que `BattleTurn.CastAt` en 1.7. No se pasan fechas desde servicios ni se validan fechas "futuras": la fecha nace con la inscripción y el filtro `from`/`to` filtra sobre ella.

**Migración:** `PersistRegistrationRegisteredAt` agrega la columna `RegisteredAt` (date, not null) a `Registrations`.

**Delimitación con el ticket:** el ticket OD2-27 mencionaba originalmente otros endpoints (listado por torneo, etc.); se mantuvo únicamente `GET /registrations` como recurso de primer nivel, con el alcance por rol, porque la letra pide filtrar por torneo, estado y rango de fechas en una misma consulta: un listado único con `tournamentId` opcional lo cubre, mientras que un endpoint por torneo no permite consultar entre torneos y uno por jugador no sirve al Organizador ni al Administrador. El ticket se actualizó el mismo día con este contrato.

**Propuesto por IA:** sí (OpenCode propuso la estructura `SelectMany` + `IsInScope` + `MatchesFilter`).

**Aceptado/Rechazado:** aceptado.

---

## 2026-10-07 — Reglas de la letra que faltaban: cascada de la cancelación, ganador en el cuadro, turno actual, ranking sin Canceladas y ELO previo al fallo

**Problema:** al contrastar `develop` con la letra y el foro antes de armar los datos de prueba aparecieron cinco desvíos que los tests no detectaban porque ninguno los pedía:
1. 2.3: "al cancelarse, sus batallas no Finalizadas pasan a Cancelada". `Tournament.Cancel()` solo cancelaba las inscripciones (un comentario lo dejaba "para 2.5") y `Battle` no tenía forma de cancelarse. En un torneo cancelado se podía seguir lanzando y fallando (con cambio de ELO y eliminación de una inscripción ya Cancelada), y sus jugadores no se podían dar de baja nunca porque `HasUnresolvedBattles` seguía viendo batallas Pending.
2. 1.3: el cuadro del detalle debe mostrar las batallas "con ambos jugadores y el ganador si lo hubiera"; `BattleResponse` no tenía ganador.
3. 1.7: la salida del listado incluye el "jugador al que le toca el turno"; `BattleSummaryResponse` no lo tenía.
4. 2.6: el foro (18/09) deja afuera del ranking por torneo a la inscripción Cancelada, y la entrada del 2026-10-06 la incluía.
5. 1.7/1.10: `EloBefore` se guardaba al crear la batalla, pero el cálculo usa el ELO al fallar. Si entre medio el jugador falló otra batalla en otro torneo, `eloDelta` sumaba las dos.

**Alternativas:**
1. Cancelación: que `TournamentService` recorra las batallas y las cancele, o que la cascada viva en `Tournament.Cancel()` con un `Battle.Cancel()` público o `internal`.
2. Ganador en el cuadro: el participante ganador completo o solo su id.
3. Turno actual: derivarlo en el cliente de `playsFirst` y la cantidad de turnos (el listado no trae turnos) o exponerlo en la respuesta.
4. ELO previo: guardar un tercer valor (`EloAtVerdict`) o reemplazar `EloBefore` al fallar.

**Decisión y justificación:**
- **Cascada en el agregado con `Battle.Cancel()` `internal` (1).** El torneo es la raíz de inscripciones y batallas: la regla "cancelar el torneo cancela lo no resuelto" es suya, igual que ya hacía con las inscripciones, y se persiste con el mismo `Update` del agregado. `internal` porque la letra dice que cancelar el torneo "es el único caso en que una batalla se cancela": ningún servicio puede cancelar una batalla suelta, y por eso tampoco hace falta validar el estado dentro de `Battle.Cancel()` (el torneo solo le pasa las Pending e InArbitration). `HasUnresolvedBattles` y la cascada comparten la propiedad privada `UnresolvedBattles`.
- **`winnerId` (2).** Los participantes ya vienen completos en la misma batalla; repetir uno sería redundante. Null hasta el fallo.
- **`currentPlayerId` en listado y detalle (3).** La letra lo pide como salida y el turno ya se deriva en `Battle.CurrentParticipant` (entrada del 2026-10-06 de EF): el DTO solo lo expone, null fuera de Pending, igual que `nextPlayerId` en 1.8.
- **Filtro `Status != Cancelled` en `RankingService` (4).** Es la aclaración del foro, que es parte de la letra.
- **Reemplazar `EloBefore` al fallar (5).** Un tercer valor agregaría una columna y una migración para un dato que nadie más usa; quién empieza la batalla se decide con el ELO al crearla en `BattleFactory` y no necesita guardarse. `BattleParticipant.UpdateElo` toma el ELO actual del jugador antes de sobrescribirlo, así `eloAfter − eloBefore` es lo ganado o perdido en esa batalla.

**Conceptos del curso:** agregados (la raíz mantiene las invariantes de sus partes), encapsulamiento (`internal` para una transición que solo dispara la raíz), datos derivados frente a redundantes, TDD (un ciclo rojo/verde por regla).

**Evidencia:** rama `fix/reglas-de-la-letra`: `Tournament.Cancel`, `Battle.Cancel`, `BattleParticipant.UpdateElo`, `RankingService`, `BattleResponse.WinnerId`, `BattleSummaryResponse.CurrentPlayerId` y `BattleDetailResponse.CurrentPlayerId`. Tests: `TournamentRoundTests.CancellingTournamentCancelsItsUnresolvedBattles`, `BattleVerdictTests.EloBeforeIsTheEloAtTheVerdictNotAtTheCreation`, `RankingServiceTests.CancelledRegistrationDoesNotEnterTheTournamentRanking` (el test que exigía lo contrario quedó solo con Accepted y Eliminated), `BattleModelsTests` (2 ciclos) y `TournamentRepositoryTests.CancelledTournamentIsReadBackWithItsBattlesCancelled`, que verifica la cascada contra la base. Postman: la carpeta nueva `battles/06 Cancelación de un torneo En curso` genera la segunda ronda con los ganadores, cancela el torneo y verifica que la batalla Pending queda Cancelled, que las Finished no cambian y que lanzar (409 `BattleNotPending`) y fallar (409 `BattleNotResolvable`) se rechazan; `battles/02` y `battles/05` validan `currentPlayerId` (el del que empieza mientras está Pending, null en las Finished); el detalle del torneo en `battles/04` valida `winnerId`; `ranking/02` arma un torneo cuya única inscripción está Cancelled y verifica que el ranking por torneo sale vacío. Contra SQL Server Express, con una base recién migrada, la colección completa pasa con newman (477 requests, 1061 aserciones).

**Propuesto por IA:** sí. Claude Code encontró los cinco desvíos al contrastar el código con la letra y el foro, y propuso la cascada en el agregado con `Battle.Cancel()` `internal`, exponer `winnerId` y `currentPlayerId` y reemplazar `EloBefore` al fallar.

**Aceptado/Rechazado:** Manuel aceptó todas las propuestas; Rodríguez, responsable de `Tournament`, aprobó el PR #30.

---

## 2026-10-08 — Revisión final contra la letra: alcance del Jugador en 1.7 y fecha y hora en 1.5

**Problema:** una revisión del PDF de diseño antes de la entrega señaló dos desvíos que el código, los tests y Postman tenían en común, porque todos seguían la misma lectura:
1. 1.7: "Un Jugador solo ve las batallas de los torneos en los que participa". `BattleService` solo le mostraba las batallas que juega, y el detalle de cualquier otra era 403.
2. 1.5: "La inscripción se crea Aceptada, registrando jugador, torneo y fecha/hora". `Registration.RegisteredAt` era `DateOnly`, sin la hora.

**Alternativas:**
1. Qué es "participa": tener una inscripción Aceptada, una no Cancelada o una en cualquier estado.
2. Jugador sin inscripción en el torneo: 403 en el listado o listado vacío.
3. Hora: `DateTime` en UTC, como `BattleTurn.CastAt`, u hora local.
4. Filtros `from`/`to` de 1.6: pasarlos a fecha y hora o seguir con fechas y compararlas con el día de la inscripción.

**Decisión y justificación:**
- **Inscripción en cualquier estado (1).** Cancelar el torneo cancela las inscripciones Aceptadas; con "no Cancelada", los jugadores de un torneo cancelado dejarían de ver las batallas que jugaron. Un Eliminado sigue participando del torneo.
- **Listado vacío y 403 en el detalle (2)**, como ya hacían el listado y el detalle (entrada de 1.7): el listado filtra y pedir por id un recurso ajeno es 403 `NotBattleParticipant`.
- **UTC (3)**, igual que `castAt`: un solo criterio para las fechas con hora de la API. La migración `StoreRegistrationTime` pasa la columna de `date` a `datetime2` sin perder datos.
- **Filtros por día (4).** La letra habla de un rango de fechas; `DateOnly.FromDateTime(RegisteredAt)` mantiene el contrato de 1.6 y una inscripción hecha a las 23:59 del día `to` sigue entrando (eso era cierto solo en UTC; desde la entrada siguiente se compara el día local).

La misma revisión corrigió la redacción del PDF y de esta bitácora sobre la transacción del fallo (entrada de EF del 2026-10-06): el resultado era atómico, pero por el contexto compartido y no por el `SaveChanges` de `TournamentRepository`.

**Conceptos del curso:** TDD (ciclos rojo/verde), migraciones Code First, mínimo privilegio aplicado a la letra.

**Evidencia:** rama `fix/letra-batallas-e-inscripcion`: `BattleService.ParticipatesIn`, `Registration.RegisteredAt`, `RegistrationService.MatchesFilter`, `RegistrationQueryResponse` y la migración `StoreRegistrationTime`. Tests: `BattleServiceTests` (2 ciclos rojo/verde y 2 de cobertura), `RegistrationTests.NewRegistrationRecordsTheDateAndTimeInUtc`, `RegistrationServiceTests.GetAllToDateIncludesRegistrationsMadeLaterThatDay` y los de integración de `BattleQueryIntegrationTests`. Postman: `battles/05` registra un jugador sin inscripción (listado vacío y 403 en el detalle) y verifica que un jugador del torneo ve todas sus batallas; la consulta de inscripciones verifica que `registeredAt` traiga la hora. Colección completa con newman: 1071 aserciones, 0 fallas. `modelo-base-de-datos.asta` muestra `RegisteredAt : datetime2`.

**Propuesto por IA:** sí. Una revisión del PDF con ChatGPT señaló los dos desvíos y las imprecisiones de redacción; Claude Code los verificó contra la letra y el código, descartó las observaciones que no se confirmaban (`IPasswordHasher` sí es Singleton y hay siete migraciones) e implementó las correcciones.

**Aceptado/Rechazado:** Manuel aceptó las correcciones; el PR queda para la aprobación de Rodríguez o Ciapessoni.

---

## 2026-10-08 — Revisión antes de la entrega: día local en 1.6, fechas UTC al leer, consultas divididas, log de errores y límites conocidos

**Problema:** una auditoría del repositorio completo antes de la entrega encontró ocho puntos. Cuatro eran defectos con un caso concreto:
1. 1.6: el filtro `from`/`to` comparaba el día UTC de `RegisteredAt`. En Montevideo (UTC−3), una inscripción de las 22:30 del día 3 se guarda como 01:30 UTC del día 4 y `to` = día 3 no la devolvía, al revés de lo que dice la entrada anterior.
2. `registeredAt`, `castAt` y `finishedAt` volvían de la base sin zona (`datetime2` no la guarda): el `POST` del fallo respondía `finishedAt` con `Z` y el `GET` de la misma batalla sin ella, aunque la especificación los declara UTC.
3. `TournamentRepository` cargaba el agregado en una sola consulta, donde las colecciones hermanas (inscripciones y rondas; participantes y turnos) se multiplican: un torneo de 64 terminado son 64 × 63 × 2 × 8 = 64.512 filas por lectura. El ranking, la consulta de inscripciones y la baja de usuarios leen todos los torneos así. EF lo advertía en el log (`MultipleCollectionIncludeWarning`).
4. `ExceptionFilter` respondía 500 con un mensaje genérico pero no registraba la excepción, aunque la especificación (sección 2) dice "detalle en el log".

Y cuatro que se analizaron sin cambiar código:
5. Concurrencia: "es tu turno" y "queda cupo" se verifican en memoria y se guardan sin control. Dos requests simultáneos pueden darle dos turnos seguidos al mismo jugador o dejar un torneo con más inscriptos que el cupo.
6. Al cancelar un torneo En curso, sus inscripciones Aceptadas pasan a Canceladas y el ranking por torneo y la lista de jugadores del detalle las excluyen: quedan solo los Eliminados.
7. Para el anónimo un torneo Cancelado da 404 en el detalle, pero `GET /tournaments/{id}/rounds` y `/mandatory-skills` del mismo torneo responden 200.
8. Los repositorios en memoria viven en `FarmeORT.DataAccess` aunque solo los usan los tests de integración.

**Alternativas:**
1. Día del filtro: el UTC (como estaba), el local del servidor, o recibir la zona del cliente.
2. Fechas sin zona: convertirlas en cada DTO, un convertidor para todo `DateTime`, o un convertidor solo en las tres propiedades con hora.
3. Agregado: consultas divididas en `WithAggregate`, configurarlas globalmente en `Program.cs`, o consultas propias para el ranking y los listados.
4. Errores: loguear toda excepción o solo las que terminan en 500.
5. Concurrencia: token de concurrencia (`rowversion`) en `Tournament` con una migración, o dejarlo como límite conocido.
6. Torneo cancelado: contar la inscripción Cancelada que jugó al menos una batalla, o mantener la lectura literal.
7. Rondas y skills obligatorias: ocultarlas al anónimo si el torneo está Cancelado, o mantenerlas públicas.
8. Repositorios en memoria: moverlos al proyecto de tests ahora o después de la entrega.

**Decisión y justificación:**
- **Día local del servidor (1).** Es el mismo reloj que ya usan `Tournament.SetDates` y `PlayerSkill` para "hoy". Fijar Uruguay solo en este filtro dejaría dos relojes en la API, y la API corre en Uruguay de todos modos. Se sigue guardando en UTC y se compara el día en la zona de un `TimeProvider` inyectado: en producción `TimeProvider.System` (la zona del servidor) y en los tests uno con la zona de Montevideo, así el caso de las 22:30 se verifica también en el runner, que corre en UTC. Recibir la zona del cliente agregaría un parámetro que la letra no pide.
- **Convertidor en las tres propiedades (2).** Uno para todo `DateTime` marcaría como UTC también `BirthDate`, que es una fecha de calendario. No cambia la columna, así que no requiere migración (`dotnet ef migrations has-pending-model-changes` lo confirma).
- **`AsSplitQuery()` en `WithAggregate` (3).** Una línea en el único lugar que arma el agregado, y las filas pasan de un producto a una suma. Las consultas propias ahorrarían más, pero son código nuevo el día de la entrega.
- **Solo los 500 (4).** Un 4xx es una respuesta esperada; un 500 es lo que hay que poder diagnosticar.
- **Límite conocido (5).** El token exige una migración y regenerar la base de prueba el día de la entrega, y con la carga esperada (corrección y demo) dos requests simultáneos sobre el mismo torneo son improbables. Queda para el Obligatorio 2: `rowversion` como propiedad sombra de `Tournament` y `DbUpdateConcurrencyException` traducida a 409. Alcanza con eso porque cada escritura pasa por `Tournaments.Update`, que actualiza la fila del torneo.
- **Lectura literal (6).** La letra (2.3) cancela las inscripciones junto con el torneo y el foro (18/09) deja afuera del ranking a las Canceladas; las rondas del detalle siguen mostrando quién jugó cada batalla. Distinguirlas exigiría una regla que ni la letra ni el foro piden.
- **Públicas (7).** La especificación las declara para el anónimo y no exponen datos de ningún usuario; ocultarlas exigiría cambiar las firmas de `IRoundService` y `ITournamentService`.
- **Después de la entrega (8).** Moverlos obliga a actualizar el diagrama de DataAccess.

**Conceptos del curso:** TDD (ciclos rojo/verde), consultas de EF Core (una sola consulta frente a consultas divididas), value converters, manejo centralizado de errores, deuda técnica explícita.

**Evidencia:** rama `fix/auditoria-entrega` (PR #34): `RegistrationService.LocalDayOf`, `FarmeORTContext.UtcDateTime`, `TournamentRepository.WithAggregate`, `ExceptionFilter` y el registro de `TimeProvider.System` en `Program.cs`. Tests: `RegistrationServiceTests.GetAllToDateUsesTheLocalDayOfRegistrationsStoredInUtc`, `TournamentRepositoryTests.DatesWithTimeAreReadBackAsUtc` y `ExceptionFilterTests.UnknownExceptionIsLoggedAsError` (3 ciclos rojo/verde), `ExceptionFilterTests.DomainExceptionIsNotLogged` y el refactor que fija la zona de Montevideo en `RegistrationServiceTests`. Colección completa con newman contra SQL Server Express: 1071 aserciones, 0 fallas, sin la advertencia de EF y con `registeredAt` terminado en `Z`.

**Propuesto por IA:** sí. Claude Code auditó el repositorio completo, propuso los ocho puntos y separó los que valía la pena cambiar el día de la entrega de los que quedan documentados.

**Aceptado/Rechazado:** Manuel pidió aplicar los que valieran la pena: se aplicaron 1 a 4 y 5 a 8 quedan documentados. En la revisión del PR, Ciapessoni señaló que con `ToLocalTime()` el test de las 22:30 no probaba nada en el runner (UTC) y preguntó si la zona era la del servidor o la de Uruguay, y que el ejemplo de `registeredAt` de la especificación seguía sin `Z`. Se aceptaron las dos observaciones: se inyectó `TimeProvider` y se corrigió el ejemplo.

---

## 2026-10-15 — Quién "participa" de un torneo al consultar sus batallas (F5)

**Problema:** la auditoría del 2026-10-08 (F5) encontró que un jugador que se inscribió y canceló su inscripción mientras el torneo estaba Abierto seguía viendo el listado y el detalle de las batallas una vez empezado el torneo. `BattleService.ParticipatesIn` aceptaba una inscripción en cualquier estado para que, al cancelarse un torneo En curso (que cancela las inscripciones Aceptadas), sus jugadores siguieran viendo lo que jugaron; eso también habilitaba a quien se retiró antes de jugar. Además, el listado filtraba en silencio (lista vacía) y el detalle respondía 403, de modo que el mismo jugador recibía respuestas distintas para el mismo torneo.

**Alternativas:**
1. Participa quien aparece en alguna batalla del torneo (literal del ticket OD2-100).
2. Participa quien tiene una inscripción no Cancelada (Aceptada o Eliminada) **o** aparece en alguna batalla.
3. Para el listado de un torneo ajeno: seguir devolviendo vacío, o responder 403 como el detalle.

**Decisión y justificación:**
- **Alternativa 2.** La 1 deja afuera al inscripto Aceptado de un torneo sin rondas todavía: su propio torneo le respondería 403 en lugar de una lista vacía. Con la 2: el retirado antes del inicio (Cancelada, sin batallas) recibe 403; quien jugó y vio cancelarse el torneo (Cancelada, con batallas) sigue viendo; el Aceptado sin rondas lista vacío; el Eliminado sigue viendo. La regla queda en `BattleService` (reusa `Plays`) y no en `Tournament`, porque solo la usa la consulta de batallas.
- **Listado con 403 (3).** El jugador que no participa recibe 403 `NotBattleParticipant` también en el listado, como pide el ticket: un torneo ajeno es un recurso ajeno, igual que en el detalle, y el front puede distinguir "no participás" de "todavía no hay batallas". Cambia la respuesta documentada del 2026-10-06 (lista vacía) para cualquier jugador ajeno al torneo.

**Conceptos del curso:** autorización por recurso (403) frente a filtrado del alcance, consistencia del contrato, TDD para reproducir un error antes de arreglarlo.

**Evidencia:** rama `fix/OD2-100-retirado-ve-batallas`: `BattleService.ParticipatesIn` y `GetAll`. Tests: `BattleServiceTests.PlayerWhoWithdrewBeforeTheStartCannotSeeTheDetailOfItsBattles` y `PlayerWhoWithdrewBeforeTheStartCannotListItsBattles` (2 ciclos rojo/verde), `PlayerWhoPlayedKeepsSeeingTheBattlesAfterTheTournamentIsCancelled` y `AcceptedPlayerListsNoBattlesBeforeTheFirstRound` (cobertura), `PlayerCannotListTheBattlesOfATournamentWhereTheyDoNotParticipate` (antes esperaba lista vacía) y la fila del listado ajeno en `BattleQueryIntegrationTests`. Postman: "Jugador sin inscripción en el torneo lista -> 403 NotBattleParticipant".

**Propuesto por IA:** sí. Claude Code propuso ampliar la definición del ticket a la alternativa 2 para no romper al inscripto sin rondas, y aplicar el 403 a todo jugador ajeno en el listado.

**Aceptado/Rechazado:** aceptado por Ciapessoni (2.º dueño), que aprobó el PR #44 el 18/10 sin pedir cambios. Del review automático de Codex se aceptó escapar el `|` de la tabla de la especificación.

## 2026-10-18 — Backend para el front: CORS configurable y datos del usuario en la sesión

**Problema:** la SPA Angular (Ob2) no podía consumir la API. Se sirve desde otro origen (`ng serve` en `http://localhost:4200`, y el día de la defensa desde la IP del laboratorio, que no se conoce de antemano), y la API no tenía CORS, así que el navegador bloqueaba las respuestas. Además, `POST /sessions` devolvía solo `{ token }`, y el front no tenía cómo saber el id, el nickname ni el rol del usuario para armar el menú y los guards.

**Alternativas:**
1. CORS: orígenes fijos en `Program.cs`, `AllowAnyOrigin` o orígenes leídos de configuración (`Cors:AllowedOrigins`).
2. Datos del usuario: un endpoint nuevo (`GET /users/me`), decodificar el token en el front (no se puede: es opaco, no es JWT) o agregarlos a la respuesta del login.

**Decisión y justificación:**
- **CORS por configuración.** Una política por defecto con `WithOrigins` sobre `Cors:AllowedOrigins` de `appsettings.json` (por defecto `http://localhost:4200`). Los orígenes se cambian sin recompilar, editando el `appsettings.json` publicado o con `Cors__AllowedOrigins__0`, que es lo que hace falta en la defensa. `AllowAnyOrigin` se descartó porque abre la API a cualquier sitio. La política admite cualquier header y método, porque el front manda `Authorization` y usa `PATCH`, y eso dispara un preflight. No habilita credenciales: el token viaja en un header, no en una cookie. `UseCors` va antes de `UseHttpsRedirection`, porque un preflight redirigido con 307 falla en el navegador. Si falta la sección, la lista queda vacía y no se permite ningún origen, sin romper el arranque.
- **Usuario en el login.** `POST /sessions` devuelve `{ token, user: { id, nickname, role } }` (`SessionResponse.FromEntity`). Agregar campos no rompe a ningún cliente, y se ahorra una llamada en cada login. Se exponen solo los tres campos que necesita el front; email, ELO y fechas quedan en `/users` y `/players`.

**Conceptos del curso:** configuración externa frente a valores en código, mismo origen y CORS (preflight), compatibilidad hacia atrás del contrato, DTO de respuesta con `FromEntity`.

**Evidencia:** rama `feature/OD2-116-cors-sesion`. Tests: `SessionIntegrationTests.Login_WithCaseVariantEmailReturns200WithOpaqueTokenAndUserIdNicknameAndRole` y `CorsIntegrationTests.RequestFromAllowedOriginReceivesAccessControlAllowOrigin` (2 ciclos rojo/verde). De cobertura: `RequestFromOriginNotAllowedDoesNotReceiveAccessControlAllowOrigin`, `OverriddenAllowedOriginsReplaceTheDefaultOne` (el origen sale de la configuración), `PreflightFromAllowedOriginAllowsAuthorizationHeaderAndPatch` y `SessionsControllerTests.Login_PassesCredentialsAndReturnsTokenAndUserWith200`. Postman: "Login valido" verifica `user`. El preflight por `http` (perfil `http`) se verificó a mano con curl.

**Propuesto por IA:** sí. Claude Code propuso poner `UseCors` antes de la redirección HTTPS, sumar el test del preflight y exponer solo id, nickname y rol.

**Aceptado/Rechazado:** aceptado por Ciapessoni (2.º dueño), que aprobó el PR #45 el 19/10 sin pedir cambios.

## 2026-10-21 — Proyecto base del front Angular: ubicación, librería de UI, token y estructura (D7, D8, D10)

**Problema:** el Ob2 pide una SPA Angular con todas las funcionalidades del Ob1 y del Ob2, y tres integrantes construyen pantallas en paralelo. Antes de la primera pantalla había que fijar dónde vive el front, con qué versiones, qué librería de UI se usa, dónde se guarda el token y cómo se reparten las responsabilidades. Así cada pantalla repite la misma receta y no reinventa la autenticación ni el manejo de errores. La letra no impone librería: solo "aconseja y fomenta" Bootstrap, Angular Material o Nebular, y pide una interfaz "fácil de utilizar, intuitiva y atractiva" según las heurísticas de Nielsen.

**Alternativas:**
1. **Ubicación (D10):** `frontend/` en la raíz del repo, fuera de la `.slnx`, o dentro de `src/`.
2. **Versiones:** la que recomienda el teórico (CLI 19.2.2), la LTS anterior (21) o la última (22.2.3, que pide Node `^24.15.0`).
3. **Librería de UI (D7):** Bootstrap (librería de estilos, solo CSS), Angular Material o Nebular (librerías de componentes).
4. **Token (D8):** `localStorage`, `sessionStorage` o cookie.
5. **Errores de la API:** cada pantalla muestra los suyos, o un interceptor los muestra en un único lugar.

**Decisión y justificación:**
- **`frontend/` fuera de la `.slnx` (D10).** `dotnet format --verify-no-changes`, que corre el check Analysis, no lo recorre, y el CI de la cátedra (solo .NET) no se entera del front. `.angular/` y `frontend/dist/` se ignoraron en el primer commit, antes de generar el proyecto.
- **Angular 22.2.3 y Node 24 LTS (24.22.0), a pedido de Manuel.** Se fijan versiones exactas en `package.json` (y `engines`) y se commitea `package-lock.json`, así `npm ci` instala lo mismo en las tres máquinas. Se usa la LTS de Node y no la 26, que todavía es "Current", porque el teórico pide LTS. Del teórico se mantienen los nombres `*.component.ts` con sufijo en la clase, `zone.js` (sus ejemplos asignan campos dentro de `subscribe`) y `skipTests`: el front no lleva TDD. Igual, la receta guarda en `signal`s el estado que llega por HTTP.
- **Bootstrap 5.3, solo el CSS (D7).** Es una librería de estilos y no de componentes: las pantallas se arman con clases sobre HTML común y no hay una API extra que aprender, lo que baja el riesgo de la curva de aprendizaje de Angular que el plan marca para el equipo. Se instala por npm y no por CDN, porque en el laboratorio hay proxy. No se usa su JS (collapse, modales), que pelea con el manejo del DOM de Angular. El menú se acomoda con `flex-wrap` y las confirmaciones usan `confirm()`. Una sola librería da consistencia en toda la aplicación. Material se descartó porque el equipo no necesita sus componentes con lógica (tablas con paginado, datepicker) para las pantallas de la letra, y su acoplamiento y su peso son mayores.
- **`sessionStorage` (D8).** La sesión muere al cerrar la pestaña, que es lo esperable en una máquina compartida de laboratorio. El token es opaco y sin expiración en la API (2026-09-30), así que en `localStorage` quedaría válido indefinidamente. La cookie se descartó porque la API lee el token del header y no habilita credenciales en CORS (2026-10-18). Se guarda junto con el usuario (`id`, `nickname`, `role`) que devuelve `POST /sessions`, y la lectura tolera un valor corrupto sin romper el arranque.
- **Estructura.** `core/` reúne los modelos de sesión y de error, `AuthService`, `ErrorService`, los dos interceptores y `roleGuard`. `shared/` tiene la alerta de error. `layouts/` tiene el layout con el menú de cada rol. `features/<funcionalidad>/` lleva `components/`, `services/` y `models/`. Es la estructura del teórico. Cada funcionalidad suma una línea lazy en `app.routes.ts` y un ítem en la lista `menuItems`, que declara sus roles, así tres personas agregan pantallas sin pisarse.
- **Errores en un único lugar.** El interceptor de errores muestra `message` y `details` de cualquier rechazo arriba de la pantalla. Si no hay cuerpo (API caída, CORS, 404/405), muestra un mensaje genérico. Ante un 401 que no sea del login, limpia la sesión y manda al login con el motivo. En el login, el 401 son credenciales inválidas y se muestra sin redirigir. Las pantallas no repiten el error: solo cortan su estado de carga. El interceptor de token agrega `Authorization: <token>`, sin `Bearer`, y solo a las URLs de `environment.apiUrl`, para no filtrar el token a otro origen.
- **Login mínimo.** El DoD del proyecto base pide un login contra la API real y el menú según el rol, así que acá va un login básico. OD2-118 lo extiende con el registro de jugador y las validaciones de la letra.
- **Logout solo con revocación confirmada.** La sesión del front se limpia cuando `DELETE /sessions` responde 204, o ante un 401 (la sesión ya no valía). Si la API no responde o da 5xx, se conserva el token y se muestra el error para poder reintentar: el token no vence, así que borrarlo sin revocar dejaría una sesión viva en el servidor sin forma de cerrarla.

**Conceptos del curso:** SPA y router con carga diferida, componentes standalone, inyección de dependencias (`inject`), observables y signals, interceptores y guards funcionales, separación `core`/`shared`/`features`, librerías de estilos frente a librerías de componentes, heurísticas de Nielsen (consistencia, visibilidad del estado del sistema, ayudar a reconocer y recuperarse de errores, prevención de errores con confirmación), almacenamiento del token en el navegador.

**Evidencia:** rama `feature/OD2-117-angular-base` (PR #46). Archivos: `frontend/package.json`, `angular.json` (`fileReplacements`, Bootstrap), `public/web.config`, `src/app/core/`, `layouts/main-layout/` y `features/auth/`, y la receta en `frontend/README.md`. Se verificó con `ng build` sin errores y contra la API real (perfil `http`): menú de anónimo, Jugador, Organizador y Administrador; «Credenciales inválidas.» sin salir del login; token inválido → login con «La sesión es inválida.»; `details` de un 400 visibles; `DELETE /sessions` → 204 (el token viaja sin `Bearer`); y el guard manda al login sin sesión y al inicio con otro rol. Esa verificación detectó un `ERROR` en la consola cuando `subscribe` no tenía callback de error, y la receta lo exige. El logout se probó con la API caída (se conserva el token y se muestra «No se pudo conectar con la API.»), con el reintento ya con la API arriba (204, se limpia la sesión y la alerta) y con un token inválido (401 → login). Esa prueba detectó que, con la API caída, la alerta decía «Failed to fetch» (el error del navegador) y que la alerta quedaba colgada al navegar a la URL actual; se corrigieron.

**Propuesto por IA:** sí. Claude Code propuso Bootstrap solo CSS, el manejo global de errores con la excepción del login, limitar el token a la URL de la API, el menú como lista de datos con roles, y documentar que la URL queda en un `chunk-*.js` para la defensa. Codex, en la review automática del PR, señaló que el logout borraba el token aunque la revocación fallara; se aceptó. Manuel eligió las versiones (las últimas de Angular y Node) y pidió alinear la estructura y las convenciones con el teórico del curso.

**Aceptado/Rechazado:** aceptado por Ciapessoni (2.º dueño), que aprobó el PR #46 el 21/10 sin pedir cambios. Del review automático de Codex se aceptaron los tres señalamientos: conservar el token si el logout falla, deshabilitar «Salir» mientras se revoca y `anonymousGuard` en el login.

## 2026-10-21 — Reglas de ELO: la regla es un dato con nombre y K, y `IEloCalculator` sigue siendo el punto de extensión (D1)

**Problema:** el Ob2 pide que el Administrador cree y modifique reglas de cálculo de ELO con un factor K, y que cada torneo use la suya. En el Ob1 el K = 32 estaba fijo dentro de `StandardEloCalculator`, la única implementación de `IEloCalculator`. Había que decidir qué es una "regla": un dato, una clase o las dos cosas.

**Alternativas:**
1. **Un dato** (`EloRule` con `Name` y `KFactor`) que el Administrador crea en ejecución; el calculador recibe K.
2. **Una estrategia por regla:** cada regla es una implementación de `IEloCalculator` registrada en DI.
3. **Las dos:** reglas con nombre que eligen una estrategia y le pasan K.

**Decisión y justificación:**
- **Un dato (alternativa 1).** Las reglas las crea el Administrador mientras la aplicación corre, y una clase nueva no se puede crear desde la UI: solo un dato puede. Lo que cambia entre reglas, según la letra, es el factor K, no la fórmula. `IEloCalculator` sigue siendo el punto de extensión de la fórmula: una fórmula nueva es una clase nueva más su registro en DI, sin tocar el fallo de la batalla. Que el calculador reciba K y que `Battle.Resolve` tome el K de la regla del torneo al fallar queda para OD2-102. La alternativa 3 suma un catálogo de estrategias que nadie pidió.
- **Reglas del atributo en `EloRule`:** el nombre se recorta y tiene de 3 a 30 caracteres, y K es un entero de 0 a 64, con los límites como constantes y la validación en los setters, igual que `Skill`. Con K = 0 el ELO no cambia, y es un valor válido.
- **`kFactor` obligatorio en el DTO.** Como 0 es un K válido, el dominio no distingue un 0 de un campo faltante. Si se copiaba el `GetValueOrDefault()` de `SkillRequest`, un `POST` sin `kFactor` creaba en silencio una regla con K = 0. `EloRuleRequest` lo rechaza con 400 «El factor K es requerido: kFactor.», como `AddPlayerSkillRequest` hace con sus ids y fechas.
- **Nombre único sin distinguir mayúsculas** (supuesto de `aclaraciones-foro-ob2.md`): lo controla el servicio (409 `EloRuleNameAlreadyExists`, excluyendo a la propia regla en el `PUT`) y lo respalda un índice único. Dos pedidos simultáneos pueden pasar el chequeo del servicio; el índice rechaza al segundo y `EloRuleRepository` traduce ese `DbUpdateException` al mismo 409 (si el nombre ya existe) en lugar de dejarlo llegar como 500. Lo señaló Codex en la review del PR #47; se aceptó.
- **Sin baja.** La letra pide alta y modificación, y borrar una regla en uso dejaría torneos sin cálculo.
- **Solo Administrador, incluidas las lecturas.** Es el único rol que asigna la regla a un torneo. Los filtros van a nivel de clase en `EloRulesController`.
- **Estándar (K = 32) con `HasData` en la migración `AddEloRules`.** Así está en la base vacía y en la de datos (los dos scripts de `Datos/sql/` se regeneraron) y no depende de un bootstrap en el arranque. Es la regla del Ob1 y la que reciben los torneos existentes en OD2-102.

**Conceptos del curso:** OCP y punto de extensión (estrategia inyectada) frente a configuración por datos, invariantes en la entidad, frontera 400/409, DTO que valida lo que el dominio no puede distinguir, datos semilla en la migración.

**Evidencia:** rama `feature/OD2-101-reglas-elo`. Ciclos rojo/verde en `EloRuleTests` (4), `EloRuleServiceTests` (6), `EloRuleRepositoryTests` (3), `InMemoryEloRuleRepositoryTests` (1), `EloRulesControllerTests` (4), `EloRuleModelsTests.RequestWithoutKFactorThrows` y `EloRuleIntegrationTests.EloRuleEndpointsRequireAdministrator` (401 sin token y 403 como jugador en los cuatro endpoints). De cobertura: los bordes (3 y 30 caracteres, K = 0 y K = 64), `StandardRuleWithKFactorThirtyTwoIsSeeded`, `AdministratorCreatesListsAndUpdatesEloRules` y `InvalidRuleIsRejectedWithItsReason`. Migración `20261021193433_AddEloRules`. Postman: carpeta `elo-rules` (17 requests, 39 aserciones) verificada con newman contra SQL Server, incluido el 409 de «estándar» contra «Estándar».

**Propuesto por IA:** sí. La decisión D1 es del plan del Ob2 (Manuel). Claude Code implementó el ticket y propuso exigir `kFactor` en el DTO para no crear reglas con K = 0 por omisión, y los filtros de autorización a nivel de clase.

**Aceptado/Rechazado:** aceptado por Ciapessoni (2.º dueño), que aprobó el PR #47 el 25/10 sin pedir cambios. Del review automático de Codex se aceptó traducir la carrera del índice único a 409; se rechazó republicar `Aplicación/` en ese PR, porque se republica una sola vez para la entrega.

## 2026-10-31 — Importadores de skills: contrato aislado y carga de plugins desde bytes en cada pedido (D4, D5)

**Problema:** el Ob2 pide importar skills con importadores que un tercero escribe sin referenciar la solución, cargados por reflection desde `Plugins/` sin recompilar ni reiniciar. Había que decidir qué ve el tercero (D5) y cómo se cargan las dll (D4). La trampa de la carga: si el contrato se carga dos veces, el `ISkillImporter` del plugin es otro tipo, `IsAssignableFrom` da `false` y el menú aparece vacío sin ningún error.

**Alternativas:**
- D5: (a) un assembly de abstracciones con DTOs propios; (b) que el plugin referencie `Domain` y devuelva `Skill`.
- D4: (a) `Assembly.LoadFrom` sobre el archivo; (b) leer los bytes y `Assembly.Load(byte[])`; (c) un `AssemblyLoadContext` collectible por plugin.

**Decisión y justificación:**
- **D5, (a).** `FarmeORT.SkillImporters.Abstractions` no referencia ningún proyecto. Tiene `ISkillImporter` (`Name`, `Parameters`, `Import(arguments)`), `ImporterParameter(Name, Label, Type, Required)`, `ImporterParameterType` (solo `Text`, por el supuesto de `aclaraciones-foro-ob2.md`) e `ImportedSkill`. `ImportedSkill` lleva los campos del alta de 2.2, todos como texto opcional (la dificultad también): el importador solo traduce el archivo, y las reglas de 2.2 quedan en un único lugar, el alta de `SkillService`, que rechaza cada skill con su motivo (OD2-105). Con (b), un cambio en `Skill` rompería los plugins de terceros, y el plugin podría saltearse las validaciones del dominio creando la entidad a su manera. Es DIP: la aplicación y los plugins dependen de la abstracción, y el contrato se puede reusar en otra aplicación. `ISkillImporterProvider` vive en `IBusinessLogic`, así el servicio de importación no sabe de reflection.
- **D4, (b).** `PluginSkillImporterProvider` explora la carpeta en cada `GetImporters()`, así que una dll copiada con la API corriendo aparece en el pedido siguiente. Lee los bytes: el archivo no queda bloqueado y se puede reemplazar o borrar, también en IIS. (a) lo bloquea. (c) permitiría descargar, pero un contexto propio resuelve las dependencias por su cuenta y es el camino más corto para cargar una segunda copia del contrato. `Assembly.Load(byte[])` crea un contexto anónimo cuyas dependencias se resuelven en el de la aplicación, de modo que el contrato se carga una sola vez.
- **Una dll que se llama como el contrato no se carga**, aunque esté en `Plugins/` (si un importador se compiló sin `<Private>false</Private>`). Si se cargara, habría dos contratos.
- **Caché por ruta y fecha de modificación.** Cada carga desde bytes deja un assembly en memoria que no se descarga. Sin caché, cada `GET /skill-importers` sumaría una copia de cada plugin. Una dll reemplazada se carga de nuevo, pero la vieja sigue en memoria hasta reiniciar: "sin reiniciar" cubre agregar una dll, como dice el supuesto del foro.
- **Se ignora lo que no se puede usar:** archivos que no son assemblies .NET (`BadImageFormatException`), assemblies sin importadores, tipos abstractos, genéricos abiertos o sin constructor vacío, plugins cuyos tipos no cargan porque les falta una dependencia (`ReflectionTypeLoadException`), e importadores cuyo constructor falla (`TargetInvocationException`). Un plugin roto no oculta a los demás.
- **Dependencias propias de un plugin:** el contexto anónimo de `Assembly.Load(byte[])` no conoce la carpeta, así que un importador que traiga su propia dll de dependencia no cargaba. El proveedor atiende `AppDomain.AssemblyResolve`, busca `<nombre>.dll` en `Plugins/` y la carga desde bytes con el mismo caché, de modo que dos plugins que comparten una dependencia reciben el mismo assembly. El contrato nunca llega a ese evento, porque lo resuelve antes el contexto de la aplicación.
- **La ruta sale de `Plugins:Path`** y se resuelve contra `AppContext.BaseDirectory`, no contra el directorio de trabajo, que en IIS es otro.

**Conceptos del curso:** DIP, OCP (un importador nuevo es una dll nueva, sin tocar la aplicación), reflection, independencia de librerías, `AssemblyLoadContext` e identidad de tipos.

**Evidencia:** rama `feature/OD2-104-contrato-plugins`, PR #49. Ciclos rojo/verde en `PluginSkillImporterProviderTests`: sin carpeta no hay importadores, el importador copiado se detecta, la dll que no es un assembly se ignora, el tipo sin constructor vacío se ignora, el contrato copiado junto al plugin no se carga otra vez (se cuentan los assemblies del proceso) un plugin sin cambios no se recarga, un plugin con una dependencia faltante no oculta a los demás, un importador cuyo constructor falla tampoco, un importador genérico abierto se ignora y un importador con su dependencia en la carpeta se detecta. Esos cuatro últimos compilan los plugins con Roslyn durante el test, porque las dependencias del assembly de prueba ya están cargadas en el proceso. Son tests de cobertura que un assembly sin importadores no agrega nada, que la carpeta se explora en cada pedido y que la dll cargada se puede borrar. El importador falso lo compila el proyecto de test, y el test copia ese assembly a una carpeta temporal.

**Propuesto por IA:** sí. D4 y D5 son del plan del Ob2 (Manuel). Claude Code implementó el ticket y propuso cargar con `Assembly.Load(byte[])` en lugar de un contexto propio, saltear la copia del contrato y el caché por fecha de modificación. La resolución de dependencias propias y el descarte de plugins cuyos tipos no cargan, cuyo constructor falla o que son genéricos abiertos los señaló Codex en la review del PR #49; se aceptaron.

**Aceptado/Rechazado:** aceptado por Ciapessoni (2.º dueño), que aprobó el PR #49 el 2/11 sin pedir cambios. Del review automático de Codex se aceptaron los cuatro señalamientos: dependencias propias, tipos que no cargan, constructores que fallan y genéricos abiertos.

## 2026-11-02 — Visibilidad de subrecursos de torneos Cancelados (OD2-99)

**Problema:** los GET de rondas y skills obligatorias permitían consultar torneos Cancelados de forma anónima y omitían validar tokens enviados, a diferencia del detalle del torneo.

**Alternativas:** repetir la condición de estado/usuario en cada controller; crear otro mecanismo de autorización; pasar viewer a IRoundService.GetAll y a ITournamentService.GetMandatorySkills; reutilizar la consulta del detalle que ya aplica la política de visibilidad. Pasar viewer permitiría consultas específicas de cada subrecurso, pero exigiría ampliar las firmas y hacer que ambos servicios apliquen la misma política del padre, extrayéndola o delegando en otro caso de uso para no duplicarla. Se descartó para este arreglo acotado porque GetDetail ya aplica esa política y proporciona los datos requeridos; no hacía falta introducir otra vía de consulta con contexto de usuario.

**Decisión y justificación:** ambos GET usan ITournamentService.GetDetail(id, viewer) y proyectan su subrecurso con los DTO existentes. Así conservan la misma política y el mismo error 404 del padre, sin copiar reglas en los controllers. Se aplica AuthenticationFilter(optional: true) para distinguir anónimo, sesión válida y token inválido; no se exige un rol particular. Se agrega ResponseCache(NoStore = true) como en el padre porque la respuesta depende de la sesión. La consulta completa resuelve también organizador y skills (máximo dos); se acepta ese trabajo adicional para reutilizar el caso de uso existente dentro del alcance acotado del arreglo. No se cambian los servicios de escritura ni sus contratos. Como corrección bloqueante de la review de Manuel, se eliminan IRoundService.GetAll e ITournamentService.GetMandatorySkills, sus implementaciones y el test directo obsoleto de obligatorias, después de confirmar que no tenían llamadas productivas. Se conserva la cobertura de consulta y visibilidad de ambos endpoints.

**Conceptos del curso:** reutilización de reglas, controllers delgados, inyección por interfaz y coherencia del contrato HTTP.

**Evidencia:** rama fix/OD2-99-cancelled-tournament-visibility. Rojo/verde de obligatorias: 4c3b7c1 / 5000cad; de rondas: 1a89db4 / dad5e6a. Cada rojo reprodujo 200 donde correspondía 404. TournamentSubresourceVisibilityIntegrationTests cubre ambos subrecursos, todos los roles, tokens inválidos, estados restantes, ids inexistentes, contenido y no-store. Se reemplaza la expectativa anterior de aceptar tokens inválidos en rondas.

**Alcance real de TDD para el 401:** el rechazo de tokens inválidos no tuvo un test rojo inicial propio. Los dos rojos anteriores comprobaron únicamente el 404 del anónimo sobre un torneo Cancelled. La autenticación opcional se agregó en los respectivos verdes y con ella llegó el 401 del filtro existente. En dad5e6a se cambió el test previo de rondas que esperaba 200 con token inválido para exigir 401; los tests parametrizados de tokens inválidos de ambos endpoints se añadieron después, ya en verde, en 72c4a9e. Esa es evidencia de regresión/cobertura del 401, no de un ciclo TDD rojo/verde independiente. Esta aclaración no modifica ni reescribe el historial.

**Propuesto por IA:** sí, Codex (modelo específico no expuesto en esta sesión) propuso reutilizar GetDetail y no-store e implementó los tests, el arreglo y los cambios documentales por encargo del usuario.

**Aceptado/Rechazado:** aceptado por Manuel (2.º dueño) en la review del PR #50. Se acepta reutilizar GetDetail(id, viewer) con AuthenticationFilter(optional: true) y no-store. En la review se pidió retirar IRoundService.GetAll e ITournamentService.GetMandatorySkills, que habían quedado sin uso, y se hizo en dc1ff96. Se acepta documentar que el 401 no tuvo un rojo propio en lugar de reescribir el historial.

## 2026-11-02 — Token Guid de concurrencia para Tournament (OD2-96, incremento 1)

**Problema:** dos contextos podían guardar versiones del mismo torneo sin detectar que el primero ya había escrito. También ocurre al modificar únicamente turnos u otros hijos.

**Alternativas:** rowversion nativo de SQL Server con emulación para SQLite; Guid gestionado por la aplicación; token sombra o propiedad de la entidad.

**Decisión y justificación:** el alcance autorizado por el autor del PR pide un Guid compatible con ambos proveedores. Tournament conserva ConcurrencyToken como propiedad, inicializada al crear la entidad, para transportar la versión persistida incluso al desconectarla. EF la configura con IsConcurrencyToken y ValueGeneratedNever. TournamentRepository.Update adjunta primero el agregado y luego asigna un Guid nuevo: EF conserva el valor original para el WHERE y persiste el nuevo con los hijos en el mismo SaveChanges. Cada Update renueva la versión, aunque solo cambien hijos o no cambien atributos. Se conserva el Update del grafo existente para limitar este incremento; su amplitud y los guardados anticipados de Resolve siguen siendo riesgos pendientes.

La migración 20261102230322_AddTournamentConcurrencyToken agrega una columna uniqueidentifier no nullable después de AddEloRules, sin reescribir migraciones. Las filas existentes reciben Guid.Empty y obtienen una versión nueva al primer Update; el token solo necesita distinguir versiones de una misma fila. Los nuevos torneos reciben un Guid generado por la aplicación. No cambia el contrato HTTP: la traducción de DbUpdateConcurrencyException a 409 queda para otro incremento.

**Conceptos del curso:** persistencia de agregados, concurrencia optimista, seguimiento de valores originales y atomicidad de SaveChanges, separación entre dominio, repositorio y API.

**Evidencia:** commit rojo 3af4ee9 reproduce la ausencia de DbUpdateConcurrencyException; verde df6921f incorpora el token. Los tests adicionales verifican rollback de un turno obsoleto, renovación en cada Update, escrituras consecutivas y entidades desconectadas. SQLite se verifica con contextos independientes e intercalado secuencial sobre la misma base en memoria, sin afirmar paralelismo de conexiones. El script SQL Server y la consistencia del snapshot se comprueban sin conectarse a una base real. El detalle de comandos y resultados se conserva en el registro local de ejecución.

**Propuesto por IA:** sí. Codex realizó el diagnóstico y propuso el Guid portable; el autor del PR autorizó esa estrategia y este incremento. Codex eligió la propiedad explícita para conservar la versión de entidades desconectadas y mantuvo la actualización del grafo para acotar el cambio.

**Aceptado/Rechazado:** aceptado por Manuel (2.º dueño) en la review del PR #51.
## 2026-11-02 — Fallo de batalla con un único guardado del agregado (OD2-96, incremento 2)

**Problema:** Resolve modificaba el fallo, la inscripción perdedora y ambos ELO; después llamaba dos veces a UserRepository.Update antes de TournamentRepository.Update. Todos comparten el DbContext Scoped, por lo que el primer SaveChanges podía guardar esas modificaciones sin validar todavía la versión del torneo. Un conflicto posterior rechazaba el request pero dejaba efectos persistidos.

**Alternativas:** una transacción explícita que abarque los tres guardados mediante una nueva unidad de trabajo por interfaz; un solo guardado del agregado que ya contiene inscripciones, participantes y ambos usuarios.

**Decisión y justificación:** conservar un único tournaments.Update después de Battle.Resolve. TournamentRepository carga ambos jugadores y persiste el grafo junto con el token del torneo. El SaveChanges relacional aplica todos esos cambios atómicamente; un conflicto revierte las escrituras de esa llamada. No se cambia UserRepository ni se agrega una abstracción transaccional para coordinar guardados que ahora son redundantes. Se retira del constructor de BattleService la dependencia IUserRepository y se actualizan sus dos llamadas directas con el refactor semántico de Rider. IBattleService y el contrato HTTP permanecen iguales; DI sigue resolviendo las interfaces restantes.

**Conceptos del curso:** agregado como frontera de persistencia, atomicidad de la transacción de SaveChanges, concurrencia optimista, cohesión y dependencias por interfaz.

**Evidencia:** el test relacional StaleResolutionPersistsNeitherVerdictNorRegistrationNorPlayerElo obtuvo DbUpdateConcurrencyException pero leyó Finished en vez de Pending antes de la corrección (3d2e407, rojo). Tras retirar los guardados anticipados pasó junto con los tests del servicio (a27f4b2, verde). La limpieza de dependencias quedó aparte (188cdd2, refactor). El test de éxito lee desde un contexto nuevo el ganador, comentario, fecha, eliminación, ELO de ambos y snapshots de participantes; también comprueba una sola llamada a SaveChanges y que la otra batalla permanece sin resolver. SQLite usa contextos independientes con intercalado determinista, sin afirmar paralelismo real ni verificación en SQL Server.

**Límites:** la excepción todavía llega como HTTP 500; no se implementa el 409. Tampoco se protege el ELO compartido entre torneos ni cambios externos de usuarios, skills o repertorio. El Update del grafo completo y las escrituras que evitan TournamentRepository.Update conservan los límites registrados en el diagnóstico. Un contexto que falló conserva objetos modificados en memoria; el alcance Scoped del request debe descartarlo, sin reintento ciego.

**Propuesto por IA:** sí. Codex identificó los guardados anticipados y propuso aprovechar el agregado existente. El autor del PR autorizó este incremento; Codex implementó el test relacional y el guardado único, y usó la skill refactoring-code de Rider para retirar la dependencia sin uso.

**Aceptado/Rechazado:** aceptado por Manuel (2.º dueño) en la review del PR #51.
## 2026-11-02 — Inscripciones concurrentes: token del agregado e índice único filtrado (OD2-96, incremento 3)

**Problema:** Register valida estado, duplicado y cupo contra el agregado cargado. El token introducido en el incremento 1 ya rechaza un segundo Update obsoleto, pero la base todavía permitía dos inscripciones Accepted del mismo jugador y torneo si un guardado omitía el token.

**Alternativas:** depender solo del token del torneo; agregar un índice único incondicional por jugador/torneo; combinar el token con un índice único limitado a Accepted. El índice incondicional impediría conservar cancelaciones e inscribirse de nuevo.

**Decisión y justificación:** se conserva RegistrationService.Register -> Tournament.Register -> TournamentRepository.Update. No requiere cambios de servicio ni arquitectura: el guardado único y el token ya protegen el último cupo. La defensa adicional es IX_Registrations_TournamentId_PlayerId, único sobre TournamentId/PlayerId con filtro [Status] = 'Accepted' AND [TournamentId] IS NOT NULL. RegistrationStatus tiene conversión a texto; el filtro usa el valor almacenado, no el ordinal del enum. SQLite ejecutó el índice y SQL Server generó el CREATE UNIQUE INDEX con el mismo predicado. Se conserva la nulabilidad existente de TournamentId: el índice protege registros asociados a un torneo y no cambia reglas de inscripciones huérfanas. Se declara explícitamente el índice anterior de TournamentId para que EF no lo suprima al agregar el compuesto.

**Migración:** 20261103005020_AddAcceptedRegistrationUniqueIndex agrega solo ese índice; Down elimina solo ese índice. No reescribe AddEloRules ni AddTournamentConcurrencyToken ni migra estados. El timestamp de la migración corresponde al día UTC siguiente; la ejecución local sigue siendo 02/11. Si una base existente tiene Accepted duplicadas, CREATE UNIQUE INDEX rechazará la migración: se debe revisar esa base antes del despliegue. Este incremento no elimina ni corrige datos de forma automática.

**Conceptos del curso:** invariante del agregado, concurrencia optimista, atomicidad del guardado e integridad declarativa en la persistencia. El índice evita duplicados; no representa ni protege por sí solo el cupo.

**Evidencia:** rojo 1964039: dos contextos preparan la misma inscripción y guardan sin Update del torneo para aislar la garantía de la base; el segundo SaveChanges no lanzaba excepción. Verde 0f6d061: el índice rechaza el duplicado con DbUpdateException y SQLite extended code 2067. Otros tests de cobertura verifican último lugar con DbUpdateConcurrencyException, duplicado mediante Update, rollback del alta rechazada y conservación del token ganador. Dos ciclos de cancelación o eliminación conservan la historia y una nueva Accepted; otro torneo admite al mismo jugador. También se consulta el texto almacenado en Status. Los casos del token ya estaban cubiertos por la implementación previa y se registran como cobertura, sin fabricar nuevos rojos. Las pruebas usan contextos independientes sobre una conexión SQLite compartida y un intercalado determinista; no simulan paralelismo de conexiones ni requests HTTP.

**Límites:** no se traduce DbUpdateException/DbUpdateConcurrencyException a 409. No se verifica SQL Server real ni se aplican migraciones a bases compartidas. El cupo sigue dependiendo de que todos los escritores usen Update del torneo; el índice sí protege duplicados Accepted aun sin ese token. Continúan pendientes las otras carreras y dependencias externas del diagnóstico.

**Referencias técnicas:** índices filtrados en EF Core (https://learn.microsoft.com/en-us/ef/core/modeling/indexes), índices parciales únicos de SQLite (https://www.sqlite.org/partialindex.html) e índices filtrados de SQL Server (https://learn.microsoft.com/en-us/sql/relational-databases/indexes/create-filtered-indexes).

**Propuesto por IA:** sí. El autor del PR pidió el índice si era compatible y pruebas deterministas; Codex propuso el filtro textual, conservar nulabilidad e índices existentes y mantener la protección de cupo por el token ya implementado.

**Aceptado/Rechazado:** aceptado por Manuel (2.º dueño) en la review del PR #51.
## 2026-11-02 — Verificación relacional de lanzamientos concurrentes (OD2-96, incremento 4)

**Problema:** comprobar que dos lanzamientos sobre la misma versión no duplican el turno y que un lanzamiento obsoleto no revierte un fallo o la cancelación del torneo, especialmente cuando el octavo turno cambia la batalla a InArbitration.

**Implementación vigente:** CastSkill carga el agregado con GetByBattleId, consulta el repertorio, valida y agrega el turno mediante Battle.Cast y ejecuta un único TournamentRepository.Update. Battle.Cast valida estado Pending, participación, alternancia, pertenencia al repertorio, unicidad de skill por jugador y obligatoriedad. El token Guid del incremento 1 y el guardado atómico del incremento 2 ya cubren los conflictos examinados.

**Decisión y justificación:** agregar cobertura relacional y conservar el código productivo. Los diez casos pasaron en la primera ejecución; no se fabricó un test rojo ni se agregaron índices, migraciones o mecanismos de sincronización. No apareció una brecha que justificara cambiar la implementación o refactorizar componentes ajenos.

**Evidencia:** BattleTurnPersistenceTests ejecuta BattleService con repositorios EF reales sobre SQLite. Mediante SavingChanges se intercala el guardado de un contexto competidor después de validar/agregar el turno obsoleto y antes de su SQL. El competidor guarda primero; el intento obsoleto lanza DbUpdateConcurrencyException. No hay sleeps, threads ni mocks de persistencia: son contextos independientes con intercalado determinista sobre una misma conexión en memoria, no requests HTTP o conexiones paralelas.

Cuatro casos cubren turno primero/octavo y misma/diferente skill; dos cubren fallo competidor mediante Resolve y dos cancelación mediante TournamentService.SetStatus. Lecturas nuevas verifican ausencia del turno rechazado, token ganador, orden, alternancia y unicidad; conservan estado, ganador/comentario/fecha, eliminación y ambos ELO del fallo, o torneo/batallas/inscripciones canceladas. Otros dos casos verifican reglas de participación, turno y skill repetida contra persistencia real, y ocho lanzamientos exitosos que terminan en InArbitration y rechazan un noveno.

**Conceptos del curso:** invariantes del agregado, concurrencia optimista, atomicidad de SaveChanges y pruebas de integración con intercalado controlado.

**Límites:** no se verifican aquí generación concurrente de rondas, ELO entre torneos ni escrituras externas al repositorio. La excepción sigue sin traducción HTTP 409. No hay nuevos índices de turnos; escrituras que eviten Update del torneo conservan el riesgo del diagnóstico. SQLite no certifica bloqueos, deadlocks ni comportamiento real de SQL Server, que continúa pendiente.

**Propuesto por IA:** sí. Codex diseñó y ejecutó las pruebas sobre el mecanismo existente; el autor del PR pidió modificar producción solo ante una brecha demostrada. Se conserva ese alcance y se registra la cobertura como tests que ya pasan, sin atribuirles un ciclo rojo/verde inexistente.

**Aceptado/Rechazado:** aceptado por Manuel (2.º dueño) en la review del PR #51.
## 2026-11-02 — Verificación relacional de generación concurrente de rondas (OD2-96, incremento 5)

**Problema:** comprobar que dos generaciones sobre la misma versión del torneo no duplican rondas, batallas ni participantes, y que una generación obsoleta no revierta una cancelación o cambios posteriores del torneo.

**Flujo inspeccionado:** RoundService.Generate carga el agregado y comprueba organizador. Para la primera ronda, Tournament.Start exige Open y cupo completo; para las siguientes, el servicio exige InProgress, ausencia de batallas sin resolver y al menos dos Accepted. EloPairingStrategy ordena por ELO descendente e id y empareja extremos; BattleFactory determina quién abre. AddRound asigna rounds.Count + 1 y valida participantes distintos y pertenecientes al torneo. Todo se guarda mediante un único TournamentRepository.Update, que renueva y compara el token Guid.

**Decisión y justificación:** conservar producción y agregar cobertura. Los ocho casos nuevos pasaron en su primera ejecución gracias al token del incremento 1 y al guardado atómico del agregado. El fallo de batalla utilizado en la preparación/finalización se beneficia también del incremento 2. No se fabricó un rojo ni se incorporó una nueva transacción, índice, migración o refactor.

**Evidencia:** RoundGenerationPersistenceTests ejecuta RoundService, BattleService, RegistrationService y TournamentService con repositorios EF reales sobre SQLite. Se intercalan dos DbContexts mediante SavingChanges: el competidor confirma después de construir en memoria la ronda obsoleta y antes de su SQL. El intento obsoleto lanza DbUpdateConcurrencyException y otro contexto verifica la base. Solo la elección aleatoria de apertura se reemplaza por IRandomChoice determinista; emparejamiento, creación de batallas y persistencia son reales. Se comparte una conexión en memoria y se intercala secuencialmente, sin afirmar requests HTTP o conexiones paralelas.

Dos casos cubren generaciones competidoras de primera/siguiente ronda; otros dos, cancelación de torneo frente a ambas. Se comprueba también la primera ronda contra la cancelación de una inscripción y contra un aumento de cupo, y la siguiente contra un competidor que genera la final, falla su batalla y finaliza el torneo. El octavo caso recorre generación, fallos, siguiente ronda y finalización sin conflicto.

Las lecturas nuevas verifican números correlativos, ids de la ronda/batallas ganadoras, conteos exactos de rondas/batallas/participantes, emparejamientos esperados, referencias de inscripción, un jugador por batalla de la ronda, un solo abridor y ausencia de jugadores con más de una batalla pendiente. También conservan token ganador, estados, cupo/nombre, inscripciones y ELO; la final conserva campeón, veredictos y ELO posterior. No queda estructura parcial de la operación rechazada.

**Conceptos del curso:** invariantes del agregado, concurrencia optimista, atomicidad de SaveChanges, pruebas relacionales y estrategias inyectadas.

**Límites:** no se prueba SQL Server real ni paralelismo de conexiones. No se agrega HTTP 409 ni protección de ELO entre torneos. La seguridad depende de que los escritores avancen el token mediante TournamentRepository.Update; no hay un nuevo índice de número de ronda que proteja guardados que eviten ese camino. Persisten las dependencias externas, el Update amplio del grafo y el límite de las lecturas divididas.

**Propuesto por IA:** sí. Codex diseñó los escenarios y el intercalado determinista solicitado por el autor del PR; los resultados justifican conservar el código existente. La cobertura se registra sin inventar un ciclo rojo/verde.

**Aceptado/Rechazado:** aceptado por Manuel (2.º dueño) en la review del PR #51.
## 2026-11-02 — Versión de User para proteger ELO compartido y referencias desconectadas (OD2-96, incremento 6B)

**Problema:** 6A reprodujo dos fallos intercalados de distintos torneos que guardaban el mismo ELO 1216 en vez de acumular 1231, y un Update de torneo desconectado que restauraba ELO 1200 después de confirmar 1216. Los tokens de torneo no comparaban versiones del usuario compartido. La cancelación con entidades seguidas sí conservaba ELO: el problema de grafos no se generaliza a ese camino.

**Alternativas:** token Guid de toda la fila User; comparar solo Elo o una versión de ELO; escrituras dirigidas sin token; transacción explícita con aislamiento para carga-cálculo-guardado. Las escrituras dirigidas solas no detectan dos cálculos que realmente cambian Elo, y una transacción limitada al guardado tampoco elimina las lecturas obsoletas.

**Decisión y justificación:** el alcance autorizado pide protección de User por Guid. User.ConcurrencyToken se inicializa en la aplicación y se configura con IsConcurrencyToken y ValueGeneratedNever, igual en SQL Server y SQLite. FarmeORTContext detecta cambios y renueva solo el valor actual del token de cada User Modified antes de SaveChanges/SaveChangesAsync; conserva el valor original leído o adjuntado para el WHERE. La fila completa queda versionada: cambios de perfil, ELO y baja lógica se detectan entre sí, aunque esto también puede rechazar operaciones concurrentes sobre atributos distintos.

Se inspeccionaron UserService (alta/perfil/baja), UserRepository, Battle.Resolve/BattleParticipant.UpdateElo, TournamentRepository y referencias de sesiones/repertorio. Centralizar en el contexto cubre los escritores EF existentes y las dos vías de guardado sin duplicar lógica por repositorio ni agregar interfaces o una nueva unidad de trabajo. Los usuarios Added conservan su Guid inicial; las referencias Unchanged no renuevan versión. UserRepository.Update desconectado conserva su versión original y rechaza una escritura obsoleta.

TournamentRepository.Update captura los usuarios ya seguidos antes de adjuntar el grafo y deja Unchanged los usuarios existentes introducidos por ese adjuntado. Así, un torneo desconectado puede cambiar su nombre sin escribir ELO ni otros datos de sus referencias de usuario. Los cambios intencionales de User deben pasar por su repositorio o realizarse sobre usuarios ya seguidos, como ocurre en Resolve; no se copian datos de usuario desde el grafo desconectado. Se conserva la renovación del token Tournament, incluso en modificaciones solo de hijos.

El guardado único de Resolve permanece intacto: un conflicto de User revierte veredicto, snapshots, inscripción eliminada, ambos ELO y token de torneo en la misma transacción de SaveChanges. No hay reintentos automáticos ni recálculo silencioso. Los DTOs mantienen sus campos anteriores: el token no se agrega al contrato HTTP.

**Migración:** 20261103021619_AddUserConcurrencyToken agrega solo Users.ConcurrencyToken uniqueidentifier no nullable después de AddAcceptedRegistrationUniqueIndex. Las filas existentes parten de Guid.Empty y su primer cambio renueva la versión; las nuevas reciben Guid.NewGuid. No se reescriben AddEloRules ni otras migraciones. Script SQL Server inspeccionado y modelo sin diferencias pendientes; no se aplicó a SQL Server real.

**Conceptos del curso:** concurrencia optimista, unidad atómica de persistencia, seguimiento de valores originales, responsabilidades de agregados y escrituras sobre entidades compartidas, compatibilidad entre proveedores.

**Evidencia:** los commits rojos de 6A se conservaron. Se repitieron sus tests antes de cambiar producción (dos fallos, dos controles aprobados). Un nuevo rojo asíncrono de perfil (0bd1e1d) y el verde del token (ab0d74d) verifican otros escritores; el rojo de escrituras incidentales en grafos desconectados (5caef62) se corrige en 14b4420. La cobertura adicional comprueba tokens de participantes, rollback del segundo rival y del torneo rechazado, perfiles y bajas desconectadas, guardado asíncrono exitoso y referencias de sesión/repertorio sin cambios de versión. La suite completa pasa 1036/1036; los detalles de comandos y logs se registran en el progreso local.

**Límites:** HTTP 409 sigue fuera de este incremento y un conflicto de versión todavía llega como 500. El contexto fallido conserva objetos modificados en memoria y debe descartarse, no reintentarse ciegamente. El control supone escrituras EF por estos caminos; SQL externo que modifique User sin avanzar su token queda fuera de la garantía. El token de User no reemplaza al de Tournament ni valida todas las dependencias externas de reglas/repertorio/skills. Falta verificar SQL Server real.

**Propuesto por IA:** sí. Codex diseñó las caracterizaciones de 6A; el autor del PR autorizó Guid y protección de todos los escritores de User. Codex propuso centralizar la renovación en el contexto y tratar referencias existentes de usuario desconectado como de solo lectura, manteniendo un solo guardado y sin nuevas abstracciones transaccionales.

**Aceptado/Rechazado:** aceptado por Manuel (2.º dueño) en la review del PR #51.

## 2026-11-02 — Conflictos de persistencia como HTTP 409 (OD2-96, incremento 7 recuperado)

**Problema:** los tokens y el índice de inscripciones ya rechazan escrituras incompatibles, pero sus excepciones llegaban como 500. Tras reiniciar el equipo sobrevivieron cuatro commits del incremento 7 y pruebas/documentación sin commitear; se inspeccionaron antes de editar y se conservaron.

**Alternativas:** convertir cualquier DbUpdateException en 409; reconocer únicamente conflictos de versión y el índice específico; agregar reintentos automáticos. Se descartan la traducción amplia, que ocultaría fallos de conexión/integridad ajenos, y los reintentos, que podrían aceptar decisiones sobre datos obsoletos.

**Decisión y justificación:** se conserva la implementación recuperada. ExceptionFilter traduce DbUpdateConcurrencyException a ConcurrencyConflict con un mensaje español fijo, sin SQL ni tokens. FarmeORTContext traduce solo la unicidad Accepted a PlayerAlreadyRegisteredException en SaveChanges síncrono y asíncrono. SQL Server requiere 2601/2627 y nombres exactos de tabla e índice entre comillas; SQLite requiere 19/2067 y el diagnóstico exacto de las dos columnas. Los demás fallos siguen su camino anterior, con 500 genérico y log para los no controlados. No cambian controllers, contratos de request, migraciones ni la frontera atómica del guardado.

**Conceptos del curso:** separación de responsabilidades entre persistencia y HTTP, concurrencia optimista, integridad declarativa, atomicidad y contrato uniforme de errores.

**Evidencia y recuperación:** se conservan e51b60b/87c8f8f y be082be/2da7c11, pares de commits rotulados rojo/verde anteriores al reinicio. Esta sesión no presenció sus ejecuciones rojas ni las recreó. Las pruebas recuperadas pasan al ejecutarlas: 76 casos dirigidos relacionales y 14 de filtro/HTTP. Verifican cancelación obsoleta, ELO obsoleto sin veredicto/eliminación/snapshots parciales, duplicado Accepted con rollback, claves foráneas y unicidad ajenas sin traducción. Las pruebas que ya pasan se conservan como cobertura, sin simular un nuevo ciclo TDD. Postman añade validaciones del contrato y del mensaje seguro; una secuencia Newman no provoca por sí sola la carrera.

**Límites:** las pruebas relacionales usan SQLite con EnsureCreated, contextos independientes y una conexión compartida con intercalados deterministas. Las excepciones SqlClient de los tests se construyen por reflection y solo verifican clasificación: no son ejecución SQL Server. El reconocimiento depende de los diagnósticos del proveedor y nombres actuales; un mensaje desconocido conserva el 500. Quedan pendientes SQL Server real, conexiones paralelas, bloqueos/deadlocks y despliegue de migraciones. Tras un conflicto se descarta el contexto Scoped; no se reintenta su estado modificado.

**Propuesto por IA:** sí. Codex recuperó el trabajo y evaluó la clasificación específica y las pruebas existentes conforme al alcance del autor del PR. **Aceptado/Rechazado:** aceptado por Manuel (2.º dueño) en la review del PR #51.

## 2026-11-03 — Revisión del contrato de concurrencia (OD2-96, PR #51)

El filtro HTTP conocía el tipo de excepción de EF Core y devolvía un código distinto de `ConcurrentModification`, el acordado en D6. La revisión de Manuel García Conde pidió que la traducción ocurriera en el contexto, junto con la del índice de inscripciones aceptadas. Se adoptó ese cambio. `FarmeORTContext` traduce los conflictos de versión tanto en `SaveChanges` como en `SaveChangesAsync`. El filtro devuelve 409 por la regla existente de `BusinessRuleException` y deriva `ConcurrentModification` del nombre de la excepción. Esto conserva la separación entre persistencia y HTTP y deja a EF Core a cargo de la atomicidad del guardado.

Codex implementó el ajuste solicitado y ejecutó las pruebas. Antes de cambiar producción, `StaleTournamentReturns409AndRollsBackCancellation` falló porque recibió `ConcurrencyConflict` al esperar `ConcurrentModification`. La misma prueba pasó con la traducción en el contexto. Se conservó la evidencia histórica del incremento anterior.

**Prueba en SQL Server.** Se aplicaron las migraciones a `FarmeORT_OD2_96_Disposable_04d38918d0e2`, una base nueva y desechable en `SQLEXPRESS`. Con la API Release y un torneo de cupo 4 con 3 inscripciones aceptadas, se enviaron en paralelo ocho `POST /tournaments/{id}/registrations` con sesiones de ocho jugadores distintos. Se obtuvo un 201 y siete 409, seis con `ConcurrentModification` y uno con `TournamentCapacityReached`. Los seis conflictos de versión devolvieron el mensaje acordado y `details: []`. El detalle HTTP y una consulta directa a `Registrations` confirmaron 4 inscripciones aceptadas. La corrida verifica la competencia por el último lugar en ese intercalado. `FarmeORT_Dev_JMC` quedó fuera de la prueba.

**Regresión.** Pasaron 116 pruebas dirigidas y las 1056 de la solución en Release con cobertura. Newman ejecutó `tournaments` y `battles` contra la misma base desechable, con 199 solicitudes y 533 aserciones sin fallas. Al terminar se detuvo la API, se eliminó la base desechable y se comprobó su ausencia.

**Prueba con el mismo jugador (review).** La corrida anterior usó jugadores distintos y el error de la auditoría era de uno solo, así que se repitió ese caso sobre `c7c0c3e`, con las migraciones aplicadas a una base desechable de `SQLEXPRESS` que después se eliminó. En un torneo de cupo 4 con 3 inscripciones aceptadas, un único proceso `curl -Z --parallel-immediate` lanzó ocho `POST /tournaments/{id}/registrations` con el mismo token. En las 10 corridas se obtuvo un 201 y siete 409 `PlayerAlreadyRegistered`, y una consulta directa a `Registrations` confirmó 4 inscripciones aceptadas. Los siete rechazos traen el mensaje de la traducción del índice (`El jugador ya tiene una inscripción aceptada en el torneo.`) y no el del chequeo previo del dominio: la carrera llegó a la base y la clasificación de `SqlException` funciona contra SQL Server real.

**Desvíos del plan.** El PR trae tres migraciones (token de `Tournament`, índice de inscripciones y token de `User`), y la regla es una por PR, porque el índice ya estaba en la solución del ticket y el token de `User` surgió al cubrir la carrera de ELO entre torneos. Además, E1-1 debía ser la primera en el orden de merge, pero `AddEloRules` (E2-1) ya estaba en `develop`, así que estas se aplican después de ella. Sobre `c7c0c3e`, `dotnet ef migrations has-pending-model-changes` no informa cambios y las migraciones se aplican sobre una base vacía.

**Propuesto por IA:** sí. Claude Code propuso repetir la prueba con el mismo jugador, la ejecutó y redactó este registro durante la review.

**Aceptado/Rechazado:** aceptado por Manuel (2.º dueño) en la review del PR #51.

## 2026-11-03 — OD2-118: registro de jugador sobre autenticación existente

**Problema:** faltaba el registro Angular; login, almacenamiento de sesión, logout y alertas ya estaban integrados por OD2-117 (PR #46).

**Alternativas:** extender formularios template-driven y servicios existentes o introducir otra infraestructura de formularios/autenticación.

**Decisión y justificación:** se conserva FormsModule/ngModel, signals, HttpClient, Bootstrap y el interceptor de errores común. Se agrega PlayerService y una pantalla lazy `/register` con anonymousGuard. El alta confirma el éxito y ofrece ingresar, sin crear una sesión implícita. Valida los límites del contrato, letras/dígitos Unicode y puntuación/símbolos, sin recortar la contraseña. La fecha se compara como día local, con ajuste del aniversario de 29/2 al 28/2 como el dominio. El backend sigue decidiendo unicidad, rol, ELO inicial y repertorio. No cambian endpoints ni persistencia.

**Conceptos del curso:** separación de responsabilidades componente/servicio, reutilización de infraestructura, inyección de dependencias y validación del cliente complementaria a las invariantes del dominio.

**Evidencia:** cambios en `frontend/src/app/features/auth`, ruta en `app.routes.ts` y guía de revisión en `frontend/README.md`.

- **Verificación manual informada por el autor del PR #52.** El registro desde Angular se probó contra la API real de ASP.NET Core y una instancia local de SQL Server 2025 Express. Se creó un jugador y se comprobó en la base que quedó persistido con rol `Player`, ELO inicial de 1200 y un hash de contraseña. El inicio de sesión fue exitoso y la interfaz reconoció el rol del jugador autenticado. También se probaron con éxito el cierre de sesión, las validaciones del formulario y los rechazos por registro duplicado. El autor obtuvo capturas del registro, el inicio de sesión y la persistencia en la base.
- **Pruebas automatizadas existentes.** Los tests de registro, sesiones y repertorio usan repositorios en memoria.
- **Verificación independiente para la revisión.** La compilación de producción de Angular (`ng build --configuration production`) terminó sin errores. En el navegador integrado se reprodujeron el registro, el inicio de sesión con rol Jugador y el cierre de sesión contra la API real con una base SQL Server Express desechable. Los mensajes de consola capturados durante el recorrido solo mostraron información de Angular y Vite, sin errores inesperados.
- **Verificación manual final informada por el autor del PR #52.** Repitió el registro, el inicio de sesión y el cierre de sesión con el panel Console de DevTools abierto. No observó errores inesperados durante el recorrido.

**Propuesto por IA:** sí, Codex (GPT-6) implementó el incremento y propuso reutilizar los formularios y confirmar el alta sin login automático.

**Aceptado/Rechazado:** Aceptado por Manuel (2.º dueño) en la review del PR #52.

## 2026-11-03 — Modelo y persistencia del registro de auditoría (OD2-112, incremento 1)

**Vigencia.** Diseño original conservado como antecedente. La firma del logger evolucionó a [User en la corrección 2](#od2-112-review-contrato); el soporte de sistema y el id nullable fueron sustituidos por el [responsable humano obligatorio](#od2-112-review-responsable). Las cantidades y nombres de pruebas de esta entrada corresponden a aquel corte.

**Problema.** Un registro debe conservar quién hizo un cambio y cuándo ocurrió, incluso si después se modifica el usuario o la entidad auditada.

**Alternativas.** Para el responsable se evaluaron guardar solo el apodo histórico, guardar solo una referencia al usuario actual o conservar juntos el identificador y el apodo del momento. Para la entidad se compararon texto libre, constantes validadas y un enum de dominio.

**Decisión y justificación.** Para un evento humano, `AuditLog` conserva un `ResponsibleUserId` positivo del mismo tipo que `User.Id` y el apodo histórico en `ResponsibleUser`. El identificador permite relacionar eventos aunque cambie el apodo, y el texto conserva lo que se veía cuando ocurrió el cambio. Ambos se guardan como valores históricos. Para un evento del sistema, `ForSystem` exige identificar el proceso de origen en `ResponsibleUser` y deja `ResponsibleUserId` nulo. Ambos caminos recortan los textos obligatorios y rechazan valores vacíos.

`AuditEntityType` restringe los registros a `Skill` y `Tournament`. El constructor rechaza valores del enum que no estén definidos. EF persiste los nombres como texto, por lo que se deben conservar como valores del esquema al evolucionar el código. El identificador de la entidad auditada es positivo y la base genera el identificador del registro.

**D3, propuesta del incremento 1.** Llamar explícitamente a `IAuditLogger` desde el caso de uso y guardar el cambio y su registro dentro de una transacción compartida. La llamada explícita permite describir el cambio con el actor y los valores anteriores y nuevos. Un decorador también tendría que recibir ese contexto y abrir la transacción antes de delegar. Un interceptor de EF detectaría escrituras, pero tendría que deducir la intención del caso de uso a partir del estado seguido por el contexto. Este incremento se limita al modelo y su persistencia. La resolución por criterio técnico delegado se registra en la entrada del 04/11/2026.

**Zona horaria (D11).** El dominio exige una fecha en UTC. EF reutiliza el conversor del contexto para recuperar la marca UTC sin cambiar los ticks. La conversión a la zona de `TimeProvider` al consultar queda pendiente para OD2-114.

**Conceptos del curso.** Invariantes de dominio, repositorio específico y separación entre dominio y persistencia.

**Evidencia.** Se escribieron las pruebas antes de implementar el contrato. La primera ejecución de `AuditLogTests` falló en compilación porque aún faltaban el enum y la API del actor. Con el modelo implementado y antes de agregar la conversión de EF, las dos variantes de `SystemLogRoundTripsAndStoresTheEntityTypeAsText` fallaron porque SQLite devolvía `0` y `1` en lugar de `Skill` y `Tournament`. Con la conversión pasaron las 235 pruebas de dominio y las 105 de acceso a datos en Release. Las pruebas verifican el identificador y el apodo histórico después de renombrar al usuario, los eventos de sistema sin id de usuario y la lectura del tipo de entidad, los ticks y la marca UTC desde otro contexto.

Los fallos y las ejecuciones verdes descritos corresponden a ejecuciones locales. Los fallos de compilación se conservan como tales y no acreditan un rojo funcional. El incremento quedó registrado en el checkpoint `d9a36ab`, sin commits rojo/verde separados.

**Uso de IA.** Codex implementó los dos refinamientos del modelo aprobados para este incremento y ejecutó las pruebas. D3 se presentó como propuesta al cerrar el incremento 1.

## 2026-11-04 — Logger explícito y transacción compartida (OD2-112, incremento 2)

**Vigencia.** Este corte describe la API inicial del mecanismo. Sus límites transaccionales siguen documentados; la composición por skill se concretó en la [corrección 2](#od2-112-review-contrato) y el soporte de sistema se retiró en la [corrección 3](#od2-112-review-responsable).

**Problema.** Los repositorios guardan inmediatamente con `SaveChanges()`. Si la auditoría falla después de un guardado de negocio ya confirmado, compartir el contexto por sí solo deja el cambio sin su registro.

**D3 y alternativas.** Manuel delegó la elección técnica. Se implementaron llamadas explícitas a `IAuditLogger` dentro de una transacción compartida. La aceptación formal de D3 se encuentra pendiente en el [PR #53](https://github.com/IngSoft-DA2/255503-302873-308985/pull/53). **Cierre:** Manuel aprobó D3 con el PR el 5/11. La llamada dispone del actor histórico, del cambio y del importador cuando corresponda. Un decorador mantendría los servicios más pequeños, pero también necesitaría recibir esos datos y envolver el guardado previo del servicio. Un interceptor de EF cubriría escrituras del contexto, aunque tendría que interpretar el grafo seguido, distinguir cambios de negocio y obtener el actor y los metadatos del importador. La llamada explícita concentra esas decisiones en el caso de uso y permite probarlas por interfaz.

**Implementación de este corte histórico.** `IAuditLogger` vive en IBusinessLogic. En esta versión, `AuditLogger` construía el `AuditLog` humano o de sistema con su API existente y obtiene una única marca UTC de `TimeProvider` por evento. La validación continúa en el dominio. `ITransactionRunner` vive en IDataAccess y ofrece `Execute<T>(Func<T>)` e `IsActive`. `TransactionRunner` abre una transacción del contexto, ejecuta el delegado y confirma al terminar. Ante una excepción intenta revertir, limpiar el ChangeTracker y disponer la transacción de forma independiente, y relanza la excepción principal con `throw;`. Los errores secundarios se registran mediante `ILogger<TransactionRunner>`; incluso un fallo del proveedor de logging permite continuar con la limpieza y conservar la excepción original. Cuando la operación y el commit terminan correctamente, un fallo posterior del disposal se propaga al llamador. Program registra logger, repositorio de auditoría y ejecutor como Scoped, junto con el mismo FarmeORTContext.

**Contrato de uso.** El futuro servicio debe entrar en `Execute` antes de mutar o guardar, con el contexto sin cambios pendientes. Dentro llama a los repositorios de negocio, obtiene el id generado y llama al logger. Los `SaveChanges()` existentes participan en esa transacción. El logger exige una transacción activa antes de llamar al repositorio, para impedir que su guardado confirme cambios pendientes fuera de ese límite. Los casos de uso deben acceder a la auditoría por el logger; `AuditLogRepository.Add` conserva su guardado inmediato y es una pieza de persistencia de nivel inferior. Toda excepción debe salir del delegado para que se revierta el conjunto.

El ejecutor rechaza transacciones anidadas y cambios pendientes al entrar. Después de un rollback se deben descartar las entidades de la operación fallida y volver a cargarlas antes de intentar otra operación. Si la limpieza finaliza correctamente, el seguimiento vacío permite iniciar una operación nueva en el mismo contexto, pero los objetos que conserva el llamador pueden mantener ids o valores asignados antes del rollback. Ante un fallo de limpieza se debe descartar el scope y su contexto. Un error de disposal posterior a un commit exitoso puede llegar al llamador con los datos ya confirmados.

El contrato es síncrono y secuencial por scope. Se rechazan `Task`, sus subtipos, `ValueTask` y `ValueTask<T>` según el tipo de retorno declarado, antes de ejecutar el delegado. Este debe completar el trabajo y devolver un resultado materializado dentro del límite transaccional. Los enumerables diferidos, los awaitables personalizados y las tareas ocultas mediante un tipo de retorno como `object` quedan fuera de ese contrato. La atomicidad cubre las escrituras que comparten ese contexto y su transacción; los efectos externos requieren su propio diseño. Para una importación parcial, el futuro llamador deberá delimitar cada ítem aceptado como una operación independiente.

**D11.** Se conserva la fecha UTC del modelo y el conversor existente al leer. La conversión de filtros a la zona de `TimeProvider` continúa pendiente para OD2-114.

**Evidencia TDD y regresión.** Primero se escribió `BusinessAndAuditSavesCommitTogetherAndReleaseTransaction`, que falló en compilación al faltar la abstracción. Pasó después de implementar el ejecutor. `PendingChangesAreRejectedBeforeTheOperationStarts` falló porque se ejecutaba el delegado con cambios previos; pasó al agregar el rechazo de entrada. La primera prueba del logger también falló en compilación al faltar su interfaz e implementación. `AuditServicesResolveFromProgramAndHaveScopedLifetimes` falló por falta del registro de IAuditLogger y pasó tras registrar los tres servicios. Estos resultados corresponden a ejecuciones locales.

Las pruebas SQLite verifican el commit conjunto, un rechazo de negocio después de ambos guardados, el fallo real del INSERT de auditoría mediante un trigger local, la ausencia de cambios desde contextos de verificación independientes y la limpieza para una operación posterior. También se verifican eventos humanos y de sistema, UTC determinista, rechazo del logger fuera de una transacción y lifetimes Scoped. La primera verificación del incremento aprobó 1038 pruebas. AuditLogger alcanzó 100 % de líneas y ramas en BusinessLogic.Tests, y TransactionRunner 100 % en DataAccess.Tests en esa ejecución.

**Corrección de preservación de excepciones.** La revisión detectó que un fallo de rollback, Clear o disposal podía reemplazar al fallo original. Antes de corregirlo, cuatro de las seis pruebas de `TransactionFailurePreservationTests` fallaron porque propagaban la excepción secundaria. Las pruebas del camino exitoso y del fallo de disposal después del commit ya pasaban. Después de separar los pasos de limpieza pasaron las ocho regresiones, incluidas las de fallos simultáneos y de logging. Se verifica la identidad de la excepción principal, su marco original en el stack trace, los intentos de limpieza posteriores y el registro de los errores secundarios.

Las cuatro pruebas que rechazan resultados asíncronos fallaron inicialmente porque el delegado se ejecutaba y el método devolvía sin error. Pasaron al agregar la comprobación previa del tipo de retorno. La ejecución dirigida final aprobó 22 casos de preservación, contrato síncrono y transacciones SQLite. La suite completa Release con cobertura aprobó 1050 pruebas, cero fallas u omitidas. El build Release y la verificación de formato aprobaron, con advertencias existentes de dependencias y carga del workspace. Toda esta evidencia corresponde a ejecuciones locales.

**Alcance de la evidencia.** La persistencia transaccional de este incremento se verificó con SQLite en memoria. La migración y la persistencia SQL Server se verificaron después en el incremento 3 y en la [corrección de responsable obligatorio](#od2-112-review-responsable); esos ensayos no acreditan todos los fallos transaccionales de SQL Server. La conexión de los servicios productivos corresponde a los tickets consumidores. Codex implementó y verificó este incremento mediante criterio técnico delegado, registrado en `1bc29c0`.

## 2026-11-04 — Migración SQL Server del registro de auditoría (OD2-112, incremento 3)

**Vigencia del esquema.** La prueba y los tipos de esta entrada corresponden a la versión original nullable. El mismo id de migración fue ajustado a NOT NULL en la [corrección 3](#od2-112-review-responsable), que conserva esta evidencia y explica la compatibilidad con instalaciones anteriores.

**Problema y base.** El modelo de los incrementos 1 y 2 todavía no tenía una tabla en la cadena de migraciones de SQL Server. Se partió del merge aprobado `4b1c64f`, con árbol limpio y las 12 migraciones de `develop` `825f528`, incluidas las tres de OD2-96. Se generó una sola migración, `20261105010633_AddAuditLogs`, mediante `dotnet ef migrations add AddAuditLogs --project src/FarmeORT.DataAccess --startup-project src/FarmeORT.WebApi --configuration Release --no-build`, usando el ensamblado Release ya verificado de esa base. El prefijo registra la hora UTC del 05/11; la ejecución local corresponde al 04/11 en America/Montevideo.

**Decisión y alternativas.** Se conserva el modelo aprobado sin agregar relaciones ni restricciones ajenas. `Up` crea únicamente `AuditLogs`: `Id int IDENTITY` como clave primaria; `OccurredAt datetime2`, `EntityType nvarchar(20)`, `EntityId int`, `Description nvarchar(max)` y `ResponsibleUser nvarchar(max)` obligatorios; `ResponsibleUserId int` nullable. El identificador humano y el apodo histórico permanecen como valores independientes de la fila actual de User; un evento de sistema conserva su origen legible y un id nulo. Una FK a Users acoplaría el historial a la existencia del usuario, por lo que no se incorpora. Tampoco se agregan relaciones a las entidades auditadas ni índices de consulta sin un patrón de acceso definido. La conversión existente persiste los nombres estables `Skill` y `Tournament`; la validación de valores del enum y de actores sigue en el dominio. Renombrar esos valores persistidos requerirá una migración deliberada.

`Down` elimina solo `AuditLogs`, con pérdida de sus registros al revertir. El designer representa el modelo completo y el snapshot incorpora únicamente el bloque de AuditLog (35 líneas); no se alteran tablas, tokens de concurrencia, índices, restricciones ni migraciones históricas. EF informa que no quedan cambios pendientes del modelo.

**D3 y D11.** Se mantiene la elección de llamadas explícitas a IAuditLogger con transacción compartida por criterio técnico delegado por Manuel; la aprobación formal del PR sigue siendo una instancia distinta. Este incremento no conecta servicios productivos ni cambia el ejecutor. Se preserva UTC en el dominio y el conversor que marca como UTC las lecturas de `datetime2`, que no guarda zona horaria. La conversión de zona al consultar continúa pendiente para OD2-114.

**Verificación SQL Server.** Un ejecutable temporal, fuera de los archivos versionables y con referencias al dominio y repositorio reales, validó SQL Server Express 17.0.1000.7 en dos bases creadas exclusivamente para esta prueba:

- `FarmeORT_OD2_112_Disposable_6cd1e87ec62a41ffa7bfaae0a85fd674`: aplicación de las 13 migraciones desde cero.
- `FarmeORT_OD2_112_Disposable_8960552a968a4a78945d3234b12ac7d6`: aplicación hasta `AddUserConcurrencyToken` (12 migraciones), inserción de un dato testigo de negocio, actualización a AddAuditLogs y reversión/reaplicación de esta última, conservando el dato previo.

En ambas se inspeccionaron los siete campos, tipos, nulabilidad, identity y clave primaria, la ausencia de FK de auditoría, los dos tokens `uniqueidentifier` y las columnas, unicidad y filtro del índice de inscripciones aceptadas. Se guardaron cuatro registros por base, combinando actor humano/sistema con Skill/Tournament, y se leyeron mediante otro DbContext: ids distintos generados, id humano y apodo histórico, id nulo y origen del sistema, nombres textuales del enum, ticks y `DateTimeKind.Utc` correctos. Los registros humanos se conservaron sin necesitar una fila de User. Se comprobó el historial completo de 13 migraciones sin pendientes. Ambas bases se eliminaron al finalizar y se confirmó su ausencia. No se utilizó `FarmeORT_Dev_JMC` ni otra base compartida. Esta prueba cubre migración y persistencia en SQL Server; no convierte las pruebas SQLite del mecanismo transaccional del incremento 2 en pruebas de ese mecanismo sobre SQL Server.

**Evidencia de regresión.** La suite completa Release con cobertura aprobó 1139 pruebas: 393 de negocio, 145 de acceso a datos (incluidas las de persistencia de auditoría), 235 de dominio y 366 de API, sin fallas ni omisiones. Build Release aprobado, con 12 advertencias existentes de dependencias y nulabilidad. Verificación de formato y `git diff --check` aprobadas; la carga del workspace del formateador mantiene su advertencia habitual. Se aplicó el formato solo a los archivos generados. Este incremento genera esquema para un modelo existente y verifica regresiones; no se atribuyen nuevos ciclos ni commits rojo/verde a estas comprobaciones.

**Conceptos y uso de IA.** Code First, evolución aditiva del esquema, identidad histórica y separación entre dominio y persistencia. Codex generó y revisó la migración, ejecutó las verificaciones y documentó los resultados, registrados en `87ceb3b`. OD2-113 y OD2-114 corresponden a la integración y consulta; la versión nullable de esta migración fue sustituida por la [corrección 3](#od2-112-review-responsable).

## 2026-11-04 — Cierre documental y contraste del DoD (OD2-112, incremento 4)

**Lectura del corte.** Se conservan los resultados de esta evaluación inicial. El contraste de aceptación se actualiza con las correcciones posteriores y con el PR #53 existente; la aceptación formal y el diagrama Astah continúan abiertos.

**Alcance y fuentes.** Se contrastó el código de `87ceb3b` con [OD2-112](https://manuelgarciaconde.atlassian.net/browse/OD2-112), la épica [OD2-82](https://manuelgarciaconde.atlassian.net/browse/OD2-82), los tickets [OD2-113](https://manuelgarciaconde.atlassian.net/browse/OD2-113) y [OD2-114](https://manuelgarciaconde.atlassian.net/browse/OD2-114), AGENTS y la plantilla de PR. Las fuentes se consultaron en lectura. Este corte documentó la arquitectura y el contraste inicial del DoD, sin cambios funcionales. El [PR #53](https://github.com/IngSoft-DA2/255503-302873-308985/pull/53) ya existe y recibió una revisión con cambios solicitados.

**Diagrama.** El [documento del mecanismo](diagramas/clases-auditoria.md) conserva un borrador Mermaid para contrastar clases y dependencias reales; SkillService y TournamentService se identifican sin integración de auditoría. La regla documental exige fuente Astah `.asta` y exportación `.png`. La validación de sintaxis Mermaid no acredita ese requisito: ambos artefactos y su verificación visual están pendientes.

**Mecanismo implementado y D3 en revisión.** Se mantienen llamadas explícitas a `IAuditLogger` desde futuros casos de uso, dentro de `ITransactionRunner.Execute` con el mismo DbContext Scoped. Manuel delegó la elección técnica; esto no equivale a la aprobación formal del PR. Se consideraron decoradores sobre los servicios con un contexto de usuario por request e interceptores de SaveChanges. Los primeros separan instrumentación, pero aún deben recibir actor, valores y metadatos y envolver el guardado previo; los segundos ven estado EF, pero deben deducir intención y evitar ruido por tokens, recursión y registros duplicados. La llamada explícita dispone del contexto semántico y es verificable por interfaz, con el riesgo de omitir una llamada: los futuros consumidores deberán cubrir todos sus caminos con pruebas.

En el corte original, el mecanismo recibía id y apodo separados o un origen de sistema con id nulo. Esa interfaz fue sustituida por [Record(User) y el contrato compartido](#od2-112-review-contrato), y el soporte de sistema fue retirado en la [corrección 3](#od2-112-review-responsable). La convención vigente toma el User autenticado del contexto del controller y lo pasa al servicio/logger; no lo obtiene del JSON ni de OrganizerId. No hay propagación productiva, ICurrentUser implementado ni lectura de HttpContext en el logger. La creación compartida futura incorporará el importador en Description cuando corresponda, con un solo registro por skill.

**Dominio y D11.** AuditLog conserva un id generado, fecha UTC, tipo e id de entidad, descripción e identidad histórica. `EntityType: AuditEntityType` sustituye al `EntityName` textual de la checklist: solo admite Skill y Tournament y se persiste con esos nombres como string. Se rechazan valores indefinidos, ids no positivos, textos obligatorios vacíos y fechas no UTC. No hay FK a usuarios ni entidades auditadas. En este corte `ResponsibleUserId` era del tipo de User.Id y nullable para el sistema; el [modelo vigente](#od2-112-review-responsable) lo exige como int positivo y NOT NULL para todo registro. El logger obtiene una única fecha UTC de TimeProvider por evento; datetime2 no guarda zona y el conversor restaura Kind=Utc al leer. La conversión de filtros y resultados a la zona de TimeProvider queda deliberadamente en OD2-114; no se declara completa la parte de consulta de D11.

**Contrato transaccional y riesgos.** Execute debe comenzar antes de mutar, con el contexto sin cambios pendientes, y envolver todos los guardados de negocio y auditoría del mismo scope. Los SaveChanges inmediatos se respetan dentro de esa transacción. El logger rechaza guardar sin una transacción activa; usar directamente AuditLogRepository.Add evita esa guarda y queda fuera del contrato de los casos de uso. Las excepciones deben salir del delegado: si este absorbe un fallo y retorna éxito, el ejecutor confirma. Ante un fallo de operación o commit se intentan rollback, Clear y disposal independientemente, conservando la excepción principal incluso si falla el logging secundario. Los objetos de la operación fallida se descartan y recargan; ante limpieza fallida se descarta el scope.

La API es síncrona y secuencial, sin anidamiento, reintentos automáticos ni idempotencia. Rechaza Task/ValueTask declarados antes de invocar el delegado; no detecta tareas ocultas como object, awaitables propios ni trabajo diferido. Los efectos externos y otros contextos no participan. Un error de disposal después de commit puede llegar con datos ya confirmados, y una pérdida de comunicación al confirmar puede dejar un resultado desconocido: no corresponde repetir la operación ciegamente. La atomicidad y los fallos de auditoría se verificaron con SQLite; los fallos de limpieza con dobles controlados. La prueba SQL Server del incremento 3 verifica migraciones y persistencia, sin certificar estos intercalados transaccionales, locks o fallos de conexión en SQL Server.

**Contraste del DoD, actualizado con las correcciones.** «Verificado» refiere al código o a la evidencia local fechada. La revisión técnica ya existe en el PR #53; su solicitud de cambios no equivale a aprobación formal.

| Requisito | Estado y evidencia |
|---|---|
| Id autogenerado y campos de AuditLog | Verificado: modelo, migración y AuditLogRepositoryTests. EntityType tipado en lugar del nombre EntityName de Jira: refinamiento revisado, que debe explicitarse al segundo dueño y en el futuro contrato de consulta. |
| Responsable humano obligatorio, estable e histórico | Verificado en las correcciones 2 y 3: Record(User), id positivo NOT NULL, instantánea de apodo y persistencia tras renombrar. El soporte de sistema anterior fue sustituido; no depende de una navegación o FK a User. |
| IAuditLogRepository, EF y SQLite | Verificado: Add/GetById, generación de ids, campos obligatorios, UTC y ambos nombres del enum. Sin API de consultas en este ticket. |
| Logger, transacción y DI | Verificado: AuditTransactionIntegrationTests, TransactionRunnerTests, TransactionFailurePreservationTests y AuditServicesRegistrationTests. No hay llamadas productivas de SkillService/TournamentService. |
| D3 y diagrama de clases | Mecanismo documentado, con aceptación formal de D3 pendiente de Manuel en el PR #53. Fuente Astah y PNG exportado pendientes; Mermaid es un borrador y no satisface la entrega documental. |
| D11 | Persistencia UTC verificada; zona horaria de consultas diferida a OD2-114, expresamente sin marcar esa parte como cumplida. |
| Una migración propia y modelo consistente | AddAuditLogs conserva su id sobre las 12 migraciones anteriores; la corrección 3 exige ResponsibleUserId NOT NULL. Up crea solo AuditLogs y Down la elimina con sus datos. Una instalación que aplicó la versión nullable requiere el procedimiento condicional documentado, sin actualización automática por conservar el mismo id. |
| Orden E1-1 → E2-1 → E5-1 | Desvío histórico: AddEloRules (E2-1) ya estaba integrado antes de los tres cambios OD2-96 (E1-1 y ampliaciones). E5-1 se agregó después de ambos sobre develop actualizado. No se cumple retroactivamente el orden literal; requiere divulgación y aceptación del segundo dueño. |
| Cobertura ≥90 % de clases nuevas | Medición histórica de este corte: AuditLog 23/23, AuditLogger 6/6, AuditLogRepository 5/5 y TransactionRunner 32/32 líneas (100 %), combinando los cuatro reportes. La corrección 3 registra la medición del modelo vigente: AuditLog y AuditLogger con 100 % de líneas y ramas. Interfaces y enum no agregan código ejecutable; las migraciones están excluidas por .runsettings. |
| Convención de commits TDD | Los incrementos iniciales no cumplen el historial exigido: d9a36ab y 1bc29c0 son checkpoints. Sus ejecuciones locales documentadas no son commits rojo/verde. Las correcciones de review posteriores sí registran ciclos funcionales reales; no corrigen retroactivamente el desvío inicial, cuya aceptación formal sigue pendiente. |
| Build, tests, formato y Analysis | Resultados locales fechados en cada incremento; la última ejecución de código, en la corrección 3, aprobó 1143 pruebas, Release y formato. La validación CI del PR #53 debe corresponder al commit sometido a revisión. |
| Rama, bitácora y migración en el PR #53 | El PR #53 de OD2-112 ya existe. La rama contiene bitácora y migración versionadas, junto con los commits de corrección documentados. La aceptación formal del segundo dueño continúa pendiente. |
| Especificación API, Postman y secuencia de operación auditada | No hay endpoints ni llamadas auditadas nuevos en OD2-112. El contrato y Postman de consultas corresponden a OD2-114; la secuencia de una operación auditada está pedida en OD2-113. Este Mermaid de clases no sustituye ese futuro diagrama de secuencia en Astah. |
| Review del segundo dueño y cierre | Manuel ya emitió una revisión técnica con cambios solicitados en el PR #53. La aceptación formal de las correcciones, D3 y los tres desvíos sigue pendiente. **Cierre:** Manuel las aceptó al aprobar el PR #53 el 5/11. La revisión interna no la reemplaza; el cierre del ticket y del PR depende de ese proceso. |
| DoD de épica OD2-82 | Pendiente fuera de OD2-112: operaciones registradas (113 y consumidores), consulta (114), UI (115), recorrido con datos reales y sección del PDF. No se marca la épica terminada. |

**Alcance diferido y aceptación pendiente.** OD2-113 conectará las llamadas de Skill/Tournament y las descripciones de cambios; la convención de User y creación compartida ya está definida en la [corrección 2](#od2-112-review-contrato) para esos consumidores, importación y suspensión. OD2-114 implementará consultas, autorización, filtros y conversión horaria; OD2-115, la UI. El PR #53 sigue sujeto a aceptación formal de Manuel, D3 y los desvíos de historial TDD, orden de migraciones y EntityName/EntityType. **Cierre:** Manuel aprobó el PR el 5/11. El diagrama Astah con PNG sigue pendiente, por lo que ese requisito documental y el DoD formal permanecen abiertos. **Cierre:** el diagrama se hizo en OD2-151 (entrada del 2026-11-05).

**Verificación final.** `dotnet build FarmeORT.slnx -c Release --no-restore --nologo -m:1 -p:UseSharedCompilation=false -v:quiet`: aprobado, 10 advertencias existentes en esta ejecución (dependencias y nulabilidad), cero errores. `dotnet test FarmeORT.slnx -c Release --no-build --no-restore --settings .runsettings --collect:"XPlat Code Coverage" --nologo -m:1`: 1139 aprobadas (393 negocio, 145 acceso a datos, 235 dominio, 366 API), cero fallas u omitidas. Los cuatro reportes de esta corrida se guardaron en el directorio ignorado TestResults de DataAccess.Tests bajo OD2-112-Increment4-1793843662890. `dotnet format FarmeORT.slnx --no-restore --verify-no-changes --verbosity minimal` y `npx ng build`: aprobados; el formateador conserva su advertencia de carga del workspace. La sintaxis del bloque Mermaid se validó con el parser de Mermaid (classDiagram), usando herramientas temporales ignoradas sin cambiar dependencias del proyecto. Git diff --check y la comprobación de whitespace del archivo nuevo aprobaron. El build Angular no sustituye un recorrido manual de la UI, fuera del alcance de este cambio documental.

Se reutiliza la evidencia SQL Server del incremento 3: instalación limpia, actualización desde las 12 migraciones, humanos/sistema, UTC, enum, tokens/índice y Down/Up preservando datos previos. Las dos bases desechables fueron eliminadas en aquella ejecución. No se crearon, alteraron ni eliminaron bases en este incremento.

**Uso de IA.** Codex contrastó fuentes, elaboró el borrador de clases y esta evaluación y ejecutó las verificaciones registradas. El resultado quedó versionado en `a55187f`. La validez técnica del borrador no acredita la entrega Astah, tratada en la [revisión documental](#od2-112-review-documentacion). Se preservan la evidencia real y la distinción entre resultados técnicos y aceptación formal.

<a id="od2-112-review-aislamiento"></a>

## 2026-11-05 — Review #53: aislamiento de auditoría en tests API (OD2-112, corrección 1)

**Problema.** La fábrica InMemoryApiFactory reemplazaba los repositorios de negocio, pero dejaba TransactionRunner y AuditLogRepository productivos. Resolverlos por DI no abría una conexión; ejecutar la operación sí podía llegar a SQL Server. Por eso el test anterior de tipos y lifetimes no detectaba el problema señalado en el punto 1 de la review.

**Corrección.** La fábrica conserva AuditLogger real y reemplaza ITransactionRunner por InMemoryTransactionRunner Scoped e IAuditLogRepository por InMemoryAuditLogRepository Singleton del contenedor de esa fábrica. El runner comparte IsActive dentro de su scope, solo lo activa durante el delegado y lo restaura mediante finally incluso ante excepciones. El repositorio conserva los registros entre requests y usa identidades incrementales independientes por fábrica; la asignación del setter privado de Id se limita al doble de tests, sin cambiar el dominio. No se incorpora ningún servicio productivo ni se conectan llamadas de negocio.

ApiDatabaseIsolation reemplaza la configuración EF heredada por una conexión ficticia y un interceptor que rechaza aperturas síncronas y asíncronas antes de abrir la conexión. La ejecución roja no usó SQLEXPRESS. AuditServicesRegistrationTests separa la comprobación de tipos productivos y lifetimes Scoped, en un host con bootstrap en memoria y conexiones bloqueadas, de la comprobación de la fábrica de tests con sus dobles y AuditLogger real.

**Evidencia TDD real.** Se agregó primero un único caso, TransactionAndRealLoggerSaveAnAuditRecordWithoutDatabaseAccess. Compiló y falló en TransactionRunner.Execute → BeginTransaction por la excepción del interceptor «Los tests API en memoria no pueden abrir conexiones de base de datos». Se guardó ese estado en `ef32c40`, `test: auditoría API en memoria sin conexiones reales [red]`. Tras reemplazar los componentes, pasaron la misma regresión y la comprobación de DI productiva (2/2), y se creó `db450ee`, `fix: aislar auditoría en la fábrica API en memoria [green]`.

Después se agregaron cuatro casos de cobertura que pasaron en su primera ejecución, sin atribuirles un rojo: lifetimes de memoria con logger real; propagación de la excepción y restauración del runner; estados activos independientes por scope con almacenamiento compartido; y persistencia entre requests HTTP con aislamiento entre fábricas. Los seis casos dirigidos aprobaron. La ruta de prueba /_tests/audit solo existe en el host de ese caso, mediante IStartupFilter, y no agrega endpoints productivos.

**Verificación y límites.** Proyecto API Release completo: 371 pruebas aprobadas con cobertura, cero fallas u omitidas. La compilación incluida en las ejecuciones dirigidas aprobó, con las advertencias existentes de dependencias y nulabilidad. La verificación de formato de los seis archivos C# afectados y git diff --check aprobaron; el formateador conserva la advertencia habitual al cargar el workspace. Las pruebas SQLite y todo el código productivo permanecen sin cambios. Estos dobles verifican DI, integración del logger y aislamiento del host: no revierten escrituras en memoria ni prueban rollback relacional, restricciones SQL o atomicidad. Esa evidencia sigue en las pruebas SQLite existentes.

**Uso de IA.** Codex reprodujo y corrigió el punto 1 de la review con el ciclo rojo/verde indicado y cobertura adicional sin rojo inventado. En ese corte no se modificaron contratos productivos, modelo ni migraciones. La evolución posterior del responsable y el esquema se registra en las [correcciones 2](#od2-112-review-contrato) y [3](#od2-112-review-responsable); la aceptación formal se distingue de la revisión interna en el PR #53.

<a id="od2-112-review-contrato"></a>

## 2026-11-05 — Review #53: contrato transaccional y responsable (OD2-112, corrección 2)

**Alcance histórico.** Esta corrección documenta Record(User) y la composición transaccional de los puntos 2 y 3. En ese corte se conservaban RecordSystem, ForSystem y ResponsibleUserId nullable; esa decisión temporal fue sustituida en la [corrección 3](#od2-112-review-responsable). No se conectaron servicios/controllers ni se implementó importación o suspensión.

**Responsable como User.** IAuditLogger.Record recibe ahora un único User en lugar de id y apodo separados. AuditLogger rechaza nulo con ValidationException y copia inmediatamente Id y Nickname a valores locales antes de obtener la fecha y construir AuditLog. El dominio conserva la validación del id positivo antes de persistir. Solo se guardan esos valores históricos: no se retiene referencia a User ni se agregan navegaciones o FKs. El logger no consulta Users ni autentica o autoriza por su cuenta; recibe el objeto que el servicio obtuvo del controller. El controller debe tomarlo de HttpContext.Items[AuthenticatedUserContext.UserKey], nunca del JSON, y pasarlo al servicio sin confundirlo con OrganizerId. El transporte por esos callers productivos aún no está implementado.

**Dueño de la transacción por skill.** Se conserva el rechazo de Execute anidado y se concreta la convención para OD2-113/105/109. El camino compartido de creación de Skill, usado tanto por el alta manual como por la importada, será el único dueño de Execute por skill. Abrirá el límite antes de construir o mutar la entidad, guardará la skill y llamará una sola vez a Record; la descripción incluirá el importador cuando corresponda. El servicio de importación llamará ese mismo camino por cada elemento, con el mismo User y los metadatos del ISkillImporter seleccionado. No envolverá el lote ni la llamada en otro Execute y no emitirá un segundo registro.

La entrada futura del camino compartido contendrá los valores Code, Name, Description, Category y Difficulty, un User obligatorio y un importerName opcional: ausente para alta manual, nombre real no vacío del importador para alta importada. Un esquema posible de firma es Create(SkillCreation input, User responsibleUser, string? importerName), con un comando de entrada de negocio; no existe ese tipo ni se cambia todavía ISkillService.Create(Skill). La construcción de Skill y la validación se harán dentro del camino transaccional. La forma completa se explicita en el [diagrama y contrato de consumidores](diagramas/clases-auditoria.md#convención-de-composición-para-od2-113-od2-105-y-od2-109); no es una nueva API implementada.

El fallo debe salir del delegado y de Execute para revertir y limpiar antes de que el importador capture el rechazo de ese ítem y continúe. Nunca se absorbe dentro del delegado para devolver éxito. Ante un resultado incierto por commit, infraestructura o limpieza se interrumpe el procesamiento y se descarta el scope, sin repetir ciegamente. Para modificación, estado y suspensión/reanudación, el caso de uso dueño abre una única transacción; sus métodos internos no abren otra. Esta convención concreta evita interpretar «caso de uso externo» como una transacción alrededor de todo el lote.

**TDD y cambios mecánicos.** La adaptación de firma, datos de prueba, callers de tests y firma Mermaid se verificó primero con 11 casos de negocio y 6 de API aprobados y quedó en ef8ca0d, refactor: recibir User como responsable de auditoría, sin etiqueta rojo/verde. Después se agregó un solo caso, NullResponsibleUserIsRejectedBeforePersistence: compiló y falló funcionalmente al observar NullReferenceException en lugar de ValidationException. Ese estado está en c67557e, test: rechazar responsable nulo antes de auditar [red]. El verde mínimo ebfeb40, fix: validar responsable y copiar su identidad histórica [green], aprobó los 8 casos entonces existentes del logger. No se cuenta ningún error de compilación como rojo.

El caso de identidad negativa y la prueba que modifica Id y Nickname del User después de Record pasaron en su primera ejecución. Se registraron sin rojo/verde en aa4bfe9, test: verificar identidad histórica e inválida del responsable. La prueba comprueba que los valores históricos no cambian. La ejecución dirigida de logger, SQLite y preservación de excepciones aprobó 22 casos. Los cambios de firma de los tests no agregan llamadas productivas.

**Verificación final.** Build Release completo aprobado, con 10 advertencias existentes y cero errores. Suite completa Release con cobertura: 1147 aprobadas (396 negocio, 145 acceso a datos, 235 dominio, 371 API), cero fallas u omitidas; incluye la regresión de aislamiento del punto 1 y el rechazo de anidamiento/rollback de SQLite. AuditLogger obtuvo 100 % de líneas y ramas en el reporte de BusinessLogic.Tests. dotnet format --verify-no-changes y la validación de sintaxis Mermaid aprobaron; se mantiene la advertencia habitual de carga del workspace del formateador. Git diff --check aprobó al cerrar la documentación. No se ejecutaron escenarios SQL Server ni se alteraron bases de datos.

**Uso de IA y alcance.** Codex aplicó la adaptación y el ciclo funcional indicado, verificó el código y documentó el contrato de consumidores. En este corte no se cambió modelo, esquema o TransactionRunner ni se conectaron integraciones. El modelo nullable fue sustituido después por la [corrección 3](#od2-112-review-responsable). Los dobles API no acreditan rollback relacional; D3 y los desvíos siguen sujetos a aceptación formal.

<a id="od2-112-review-responsable"></a>

## 2026-11-05 — Review #53: responsable humano obligatorio (OD2-112, corrección 3)

**Decisión que sustituye al modelo anterior.** Se exige responsable humano para todo registro y se retira el soporte de sistema sin consumidores. Las entradas anteriores conservan la versión nullable y su evidencia como historia; el contrato vigente es el de esta corrección y Record(User). La aprobación formal de Manuel y D3/desvíos se mantiene pendiente en el PR #53. **Cierre:** Manuel aprobó el PR el 5/11. El estado del entregable Astah se detalla en la [revisión documental](#od2-112-review-documentacion).

**Modelo actual.** Se retiraron IAuditLogger.RecordSystem, su implementación, AuditLog.ForSystem y el constructor privado nullable. El constructor público concentra las validaciones existentes y exige ResponsibleUserId int positivo; ResponsibleUser continúa siendo la instantánea legible obligatoria. Record recibe User, rechaza nulo y copia Id/Nickname como antes, sin conservar la referencia ni agregar FKs o navegaciones. Toda auditoría requiere responsable humano; no se inventa un id para un proceso de sistema. UTC, Skill/Tournament como nombres estables y la convención transaccional de la corrección 2 se mantienen. No se conectaron servicios productivos.

**Rojo/verde real.** Primero se agregó un solo escenario SQLite, DatabaseRejectsNullResponsibleUserId: INSERT directo con NULL únicamente en ResponsibleUserId y valores válidos en los otros campos. El esquema actual creado con EnsureCreated lo aceptó y Assert.ThrowsExactly falló por no recibir ninguna excepción; la ejecución compiló. Se registró en 58a44b7, test: rechazar responsable NULL en persistencia de auditoría [red]. En ese mismo paso se corrigieron los INSERT de los cinco casos anteriores de campos obligatorios para que aporten un id humano válido cuando prueban otro campo, evitando falsos positivos.

El verde bd4b4da, fix: exigir responsable humano en toda auditoría [green], cambia la propiedad a int, retira las entradas de sistema y ajusta la migración/metadata y las pruebas que necesitaban adaptación mecánica. El nuevo caso verifica la restricción NOT NULL con SqliteExtendedErrorCode 1299 y el nombre AuditLogs.ResponsibleUserId. Pasaron 21 casos dirigidos de persistencia/runner y luego 60 casos afectados de dominio, negocio, datos y API. No se atribuyen rojos adicionales a los reemplazos de casos de sistema por casos humanos ni a errores de compilación.

**Cobertura conservada.** Los dos round-trips de enum textual ahora usan actores humanos y comprueban Skill/Tournament almacenados como string. Los casos de reloj UTC, ticks, ids generados, materialización desde otro contexto, historial después de renombrar al usuario y rollback de negocio/auditoría siguen vigentes. Los dos caminos de commit integrado se ejercitan con dos responsables humanos. Se retiraron cinco casos exclusivamente de sistema que dejaron de tener contrato y se agregó el caso NOT NULL: por eso el total pasa de 1147 a 1143, sin omitir pruebas ni perder la cobertura requerida de enum, UTC o persistencia.

**Esquema y migración única.** Se conserva la identidad 20261105010633_AddAuditLogs y las 12 migraciones anteriores. Up sigue creando solo AuditLogs y Down solo la elimina. El único cambio de esa creación es ResponsibleUserId int NOT NULL; Designer y ModelSnapshot declaran Property<int> coherentemente. No se agrega DEFAULT, FK, navegación ni otra migración. La positividad se valida en el dominio; la restricción relacional nueva es NOT NULL. EF migrations has-pending-model-changes, con Release compilado, aprobó sin diferencias; esto comprueba modelo/snapshot, no actualiza ni certifica por sí solo el esquema de bases instaladas.

**Compatibilidad con instalaciones previas.** Quien ya aplicó la versión nullable no recibirá este cambio al ejecutar database update: EF identifica la migración por su id, que permanece igual. No se debe borrar su fila del historial ni hacer downgrade/reaplicación de AddAuditLogs sobre registros existentes, porque Down elimina la tabla y sus datos. No se modificaron bases existentes ni se borraron datos previos.

Se inventarió la instancia local SQLEXPRESS en solo lectura. La única base de usuario listada, FarmeORT_Dev_JMC, no tiene AuditLogs (OBJECT_ID NULL) y registra cero aplicaciones de 20261105010633_AddAuditLogs. No se detectó una instalación anterior fuera de las bases desechables documentadas en esa instancia. No se inspeccionaron instalaciones de otros integrantes o servidores; deben verificarse antes de desplegar.

**Procedimiento condicional de actualización, preparado pero no ejecutado.**

1. El dueño de cada instalación debe inventariar historial y nulabilidad real, y respaldar la base antes de autorizar cualquier cambio.
2. Si AddAuditLogs ya figura aplicada, revisar de forma no destructiva las filas con ResponsibleUserId NULL o no positivo, junto con las fuentes de atribución humana disponibles. El resultado de has-pending-model-changes no reemplaza esa revisión.
3. Cualquier atribución debe basarse en evidencia del responsable humano real y preservar la descripción/apodo históricos. No rellenar con 0, un administrador arbitrario o un usuario ficticio; no eliminar registros. Si no se puede atribuir, detener la actualización y acordar la política con el dueño/Manuel.
4. Preparar y aprobar un cambio de esquema hacia adelante, mediante script específico versionado o una corrección de migración autorizada por coordinación. Su objetivo es hacer ResponsibleUserId int NOT NULL después de resolver los datos, sin tocar otras columnas, restricciones ni el historial aplicado. Este incremento no incluye ni ejecuta ese cambio sobre instalaciones existentes.
5. Verificar materialización, integridad de registros y nulabilidad después del cambio autorizado, antes de usar los nuevos binarios. No iniciar operaciones nuevas sobre una instalación anterior sin reconciliar su esquema y sus datos.

**SQL Server real, separado de SQLite.** Un verificador temporal aplicó las 13 migraciones mediante Database.Migrate a la base nueva FarmeORT_OD2_112_Human_Disposable_82a89125efa74eaeb33d7fd3c5f63415 en SQL Server Express 17.0.1000.7. Se inspeccionaron los siete campos obligatorios, la identity y PK, ausencia de FK/navegación de auditoría, metadatos de concurrencia de User y Tournament y el índice único filtrado de inscripciones aceptadas con sus columnas originales. Se guardaron eventos humanos de Skill y Tournament, se renombró al usuario y se materializaron los registros en contextos independientes: id/apodo históricos, nombres del enum y ticks/Kind UTC correctos. Un INSERT con solo el responsable NULL fue rechazado por SQL Server con error 515 y no agregó filas. La base creada por esa ejecución se eliminó y se confirmó su ausencia. La prueba de SQL Server ejecuta la cadena de migraciones; las pruebas SQLite usan EnsureCreated y no acreditan esa cadena de DDL.

**Cierre técnico.** Release aprobado (10 advertencias existentes, cero errores); suite completa con cobertura: 1143 aprobadas, cero fallas u omitidas (394 negocio, 146 datos, 232 dominio, 371 API). AuditLog en Domain.Tests y AuditLogger en BusinessLogic.Tests alcanzaron 100 % de líneas y ramas. Formato completo --verify-no-changes, parser Mermaid y git diff --check aprobados; permanece la advertencia habitual de carga del workspace del formateador. La evidencia de rollback continúa en SQLite; esta prueba SQL Server cubre migración, restricciones y persistencia, sin atribuirle ensayos de todos los fallos transaccionales.

**Uso de IA y límites.** Codex reprodujo el rojo relacional, implementó el cambio solicitado, adaptó casos humanos, verificó ambos proveedores y documentó la compatibilidad. La evidencia histórica del soporte de sistema se conserva como sustituida. La integración de operaciones corresponde a OD2-113/105/109; la aceptación formal de Manuel/D3/desvíos y el entregable Astah siguen abiertos.

<a id="od2-112-review-documentacion"></a>

## 2026-11-05 — Review #53: vigencia documental y diagrama Astah (OD2-112, corrección 4)

**Problema y criterio.** Las entradas iniciales mezclaban estados operativos ya superados con decisiones y evidencia: documentación sin commit, un PR futuro y Mermaid presentado como entrega suficiente. Se corrigió esa lectura conservando las alternativas, justificaciones, límites, uso de IA y resultados fechados. Los cortes anteriores identifican ahora las decisiones sustituidas y enlazan sus correcciones. El seguimiento operativo detallado permanece en PROGRESO privado.

**Contrato vigente.** Record recibe User y copia Id/Nickname como valores históricos; ResponsibleUserId es int positivo y NOT NULL, sin navegación ni FK. La [corrección 2](#od2-112-review-contrato) define la composición transaccional por skill y la [corrección 3](#od2-112-review-responsable) sustituye el soporte de sistema. La integración de operaciones e importación/suspensión corresponde a OD2-113/105/109; las consultas y conversión horaria de D11, a OD2-114; la UI, a OD2-115. Se conservan el límite síncrono de Execute, sus riesgos de limpieza/resultado incierto y la distinción entre rollback SQLite y verificación de migraciones SQL Server.

**Compatibilidad preservada.** AddAuditLogs conserva el identificador 20261105010633_AddAuditLogs. La advertencia y el procedimiento condicional para instalaciones que aplicaron la versión nullable permanecen sin cambios en la corrección 3; ese procedimiento no se ejecutó.

**Diagrama y regla documental.** La [regla del repositorio](../AGENTS.md#layout-del-workspace) exige fuente `.asta` y exportación `.png` realizadas en Astah. El [documento del mecanismo](diagramas/clases-auditoria.md) conserva un borrador coherente con el código actual y el contrato de consumidores. La fuente nativa, su apertura en Astah, el PNG y su verificación visual siguen pendientes porque Astah no está disponible en este entorno. Mermaid no acredita ese requisito. Al completar la fuente nativa se retirará el borrador editable, se enlazará la fuente y se mostrará su exportación, preservando los diagramas generales existentes.

**Aceptación formal y desvíos.** El [PR #53](https://github.com/IngSoft-DA2/255503-302873-308985/pull/53) existe y recibió cambios solicitados. Manuel delegó la elección técnica de D3; la revisión interna de las correcciones no equivale a su aceptación formal. D3 y estos tres desvíos continúan pendientes de esa aceptación:

| Desvío | Situación que debe conservarse visible |
|---|---|
| EntityName → EntityType | Cambió la propiedad y la columna persistida, además de usar AuditEntityType con los nombres estables Skill/Tournament. No es solo una diferencia de presentación; el contrato de consulta futuro debe resolver su correspondencia. |
| Commits TDD iniciales | d9a36ab y 1bc29c0 son checkpoints sin commits históricos [red]/[green]. La evidencia local se conserva y los ciclos reales posteriores no subsanan retroactivamente ese desvío. Los errores de compilación no cuentan como rojos funcionales. |
| Orden de migraciones | E2-1 ya estaba integrado antes de E1-1; E5-1 se agregó sobre ambos tras sincronizar develop. Se conserva la historia real, sin afirmar cumplimiento retroactivo del orden previsto. |

**Cierre:** Manuel aprobó el PR #53 el 5/11, con D3 y los tres desvíos tal como quedan descritos en la tabla.

**Verificación de este cambio.** Se contrastaron firmas, propiedades y dependencias con el código, enlaces locales y anclas, la ausencia de los artefactos nativos todavía pendientes y whitespace. No se repitieron suites, builds ni escenarios SQL Server por tratarse de documentación. No se realizó verificación visual de una exportación Astah ni se da por cerrado ese requisito o el DoD formal.

**Uso de IA.** Codex depuró la vigencia documental y contrastó el contrato con la implementación, conservando la evidencia histórica y los límites de la verificación. La fuente Astah y su exportación no fueron generadas por otro medio ni presentadas como terminadas.

## 2026-11-05 — Diagrama de clases de auditoría en Astah (OD2-151)

**Problema.** El diagrama de clases de OD2-112 era un borrador Mermaid, y la regla de `docs/diagramas/` exige una fuente `.asta` con su exportación `.png`.

**Alternativas.** Dibujarlo a mano en Astah o generarlo con la API de Astah. Se generó con la API porque el resultado es un proyecto nativo, editable en Astah como los demás.

**Decisión y justificación.** `clases-auditoria.asta` queda como única fuente del diagrama, y `clases-auditoria.png` es su exportación con `astah-command`. Se retiró el bloque Mermaid. Las clases se agrupan por assembly y las interfaces llevan sus operaciones, igual que en los demás diagramas de clases. Los campos inyectados por constructor se dibujan como asociaciones navegables con el nombre del campo. `SkillService` y `TournamentService` no aparecen, para no presentar como hecha la integración de OD2-113, OD2-105 y OD2-109. Esta entrada sustituye lo que las correcciones anteriores de OD2-112 dicen sobre el diagrama pendiente.

**Conceptos del curso.** Vista lógica de 4+1, realización de interfaces, dirección de dependencias entre assemblies (DIP).

**Evidencia.** El `.asta` se reabrió con la API y su modelo se contrastó con el código de `e505148`: `Record` recibe `User`, `ResponsibleUserId` es `int` y no existen `RecordSystem`, `ForSystem` ni una relación de `AuditLog` a `User`. El PNG se revisó visualmente: sin recortes ni clases superpuestas.

**Propuesto por IA:** sí, Claude Code generó el proyecto con la API de Astah a pedido de Manuel. El programa generador no se versiona, porque la fuente es el `.asta`.

**Aceptado/Rechazado:** Manuel, responsable de OD2-151, pidió generarlo por este medio. Falta la review del PR. **Cierre:** el diagrama entró como commit de Manuel en el PR #53 de Ciapessoni (OD2-112), que Manuel aprobó y mergeó el 5/11; no tuvo una review separada.

## 2026-11-05 — Listado público y filtros de torneos (OD2-119, incremento 1)

**Problema y base.** El menú ya ofrecía Torneos pero no existía su ruta. Se actualizó develop por fast-forward a `b595e9e`, que integra el PR #53, y se creó `feature/OD2-119-consulta-torneos` desde esa base limpia. Este incremento conecta solo el listado con el GET existente; el detalle y las integraciones de otros tickets conservan su alcance separado.

**Alternativas, decisión y justificación.** Se comparó guardar filtros solo en memoria o conservarlos en query params. Se eligió la URL como fuente de la búsqueda aplicada para admitir recarga y navegación, con un borrador de formulario independiente: editar no consulta y Reintentar no aplica cambios sin enviar. Filtrar valida y navega; Limpiar elimina filtros. Una búsqueda nueva cancela la suscripción HTTP anterior, y al destruir el componente se cancelan suscripciones, evitando que respuestas antiguas reemplacen la consulta vigente.

Se reutilizaron componentes standalone, rutas lazy, FormsModule, signals y Bootstrap, sin dependencias adicionales. El servicio tipado usa environment.apiUrl y los parámetros status/from/to/name/mandatorySkillId; omite vacíos. Las fechas permanecen como strings ISO de calendario tanto al consultar como al mostrar, evitando desplazamientos de zona horaria. Ambos extremos son opcionales; el rango igual es válido y el invertido se rechaza localmente. La superposición corresponde al servidor.

El catálogo de obligatorias reutiliza SkillService sin filtrar activas: una skill histórica inactiva sigue siendo buscable y se identifica en el selector. Un id aplicado no presente en el catálogo se conserva explícitamente. La tabla muestra los datos y conteos originales, sin recomputar inscripciones ni inventar valores. Solo se ofrecen los estados actuales Open/InProgress/Finished/Cancelled, con nombres en español. La ruta es pública y la API mantiene la autorización y exclusión de Cancelados para anónimos; el cliente no simula esa regla ni agrega guard de rol.

**Estados y límites.** Se distinguen carga, vacío y error, con reintento del listado y del catálogo. Los rechazos usan el interceptor y la alerta centrales para message/details. No se conectan detalle, ELO, suspensión, cuadro, escrituras ni auditoría. No hay enlaces a un detalle inexistente ni cambios backend o de esquema. Los contratos futuros no se presentan como implementados.

**Conceptos del curso.** Separación entre presentación y acceso HTTP, tipado del contrato, composición por inyección y reutilización de infraestructura transversal; estado reactivo de UI y cancelación de trabajo obsoleto. La URL expresa la consulta aplicada y el formulario conserva su estado transitorio.

**Evidencia y aceptación pendiente.** Build Angular productivo aprobado con Node 24.22.2, sin errores (541,34 kB iniciales), y formato/whitespace verificados. Se recorrió la pantalla real como anónimo con el servidor API no disponible: formulario, error central de conexión, filtros combinados, rango igual/invertido, extremo desde opcional, limpiar, reintentar con borrador distinto y recarga de query params. Se inspeccionó la presentación y consultó la consola, sin excepciones Angular registradas; el error previo de navegación al servidor Angular aún inaccesible no acredita un defecto de la aplicación.

La API predeterminada no pudo iniciar porque SQL Server rechazó abrir FarmeORT en SQLEXPRESS (4060). No se aplicaron migraciones ni se alteraron bases para superar ese impedimento. No se usaron datos simulados como evidencia. Quedan pendientes el listado y catálogo con datos reales, los cuatro perfiles, filtros contra resultados persistidos, vacío real, message/details con cuerpo API, recuperación después de restablecer la API y comprobación de respuestas fuera de orden con red lenta. La guía frontend detalla el recorrido pendiente; el ticket no se declara aceptado ni terminado.

**Uso significativo de IA.** Codex implementó la ruta, modelo, servicio y presentación, propuso la separación URL/borrador y verificó build y comportamientos locales. Se eligieron cancelación HTTP y fechas ISO sin conversión por sus efectos observables sobre consultas sucesivas y fechas de calendario. No se atribuyen commits rojo/verde: el frontend no exige TDD. La revisión humana y la verificación funcional contra API real permanecen pendientes.

### Verificación real posterior del incremento 1 (05/11/2026)

Esta evidencia resuelve el impedimento de entorno del corte anterior, cuyo resultado inicial se conserva como historia. A indicación del usuario se aplicaron las migraciones existentes y se inició la API. Antes de ejecutar DDL se confirmó en master que FarmeORT no existía, con permisos sysadmin y visibilidad de todas las bases. La creación e inicialización se dirigió exclusivamente a FarmeORT en SQLEXPRESS, sin apuntar a FarmeORT_Dev_JMC. La compilación secuencial aprobó y `database update --no-build` aplicó las 13 migraciones; no se generaron archivos de migración ni se cambió el backend. `dotnet run --project src/FarmeORT.WebApi --launch-profile http` quedó escuchando en localhost:5193.

Se crearon por la API datos de prueba identificados QA119 en esa base nueva: Alfa (10..20/01/2030), Beta cancelado (21..25/01/2030), Gamma (01..05/02/2030), cupos 4, skill obligatoria histórica luego desactivada, skill activa de control, jugador y una inscripción Accepted en Alfa. Son respuestas y persistencia reales, sin servidor simulado. El GET y la pantalla coincidieron: anónimo recibió Alfa/Gamma; Jugador, Organizador y Administrador recibieron los tres. El filtro Cancelled produjo vacío anónimo y Beta para cada rol autenticado. Se contrastaron códigos, nombres/descripciones, fechas ISO, cupos, conteos 1/0 y organizador.

En navegador se verificaron filtros individuales de nombre/estado/desde/hasta/skill inactiva, los cinco combinados, igualdad de extremos en 20/01 con inclusión de Alfa por superposición, rango invertido sin cambiar la búsqueda, nombre sin coincidencias, limpiar, recarga y Atrás/Adelante. Se esperó la URL y el resultado final de cada consulta para no confundir la tabla anterior con la respuesta nueva. Al detener y restablecer la API, Reintentar recuperó Gamma manteniendo la URL aplicada mientras el borrador conservaba «Alfa sin aplicar»; desapareció el error central. La consulta final de logs del navegador devolvió cero errores/advertencias registrados y la tabla se inspeccionó visualmente en escritorio, con captura local del listado anónimo.

No se atribuye a este recorrido una prueba deliberada de respuestas fuera de orden con red lenta, revisión móvil ni un rechazo con details no vacíos: siguen pendientes. Se conserva la protección por cancelación de HTTP y el manejo central existente. El build productivo y el formato del incremento anterior siguen siendo aplicables, ya que esta continuación solo agrega evidencia documental. Codex ejecutó el recorrido y registró resultados; la aceptación humana del incremento y el resto de OD2-119 permanecen pendientes. Los datos QA119 quedan identificados en FarmeORT para repetir la revisión, sin eliminar la base ni modificar datos ajenos.

### Cierre de comprobaciones pendientes y corrección de evidencia visual (05–06/11/2026)

**Alcance.** Se completaron los tres pendientes del corte anterior con la API y los datos QA119 existentes. No se recrearon bases, no se modificó FarmeORT_Dev_JMC y no cambió código, configuración versionada, tests o migraciones. El coordinador informó revisión de implementación sin bloqueantes; esa revisión y esta evidencia no sustituyen la aceptación humana del incremento.

**Solapamiento observado.** Se usó un proxy temporal Node, limitado a loopback:5193, frente a la misma API ejecutada en localhost:5194. El proxy conservaba cuerpos y cabeceras de respuesta originales. La solicitud A, GET /tournaments?name=Alfa, recibió un 200 real con QA119ALFA; su entrega se retuvo hasta 15 segundos. Durante la carga se inició B, name=Gamma, sin demora. El registro HTTP mostró respuesta A recibida y retenida (id 1), respuesta B 200 entregada (id 2) y conexión A cancelada por el navegador antes de su entrega. La tabla mostró QA119GAMA y tanto URL como filtros aplicados conservaron Gamma. No hubo entrega tardía de A. Se verificó la cancelación esperada de la suscripción, sin retirar la protección ni fabricar una respuesta fuera de orden.

**Validación real y alerta completa.** Solo para la búsqueda QA119DETAILS, el proxy intervino la solicitud agregando status=InvalidQA119, from=not-a-date y mandatorySkillId=not-an-int. El servidor respondió 400/Validation con «La solicitud tiene campos con un tipo o formato inválido.» y tres detalles de conversión, uno por filtro. Se compararon mensaje y lista renderizados con el cuerpo registrado: el mensaje estaba presente y los tres detalles coincidían en contenido y orden. No se reemplazó ni editó la respuesta. Esta entrada inválida es instrumentación de prueba, no una capacidad habitual del formulario. En la captura móvil se leían el mensaje y los detalles completos.

**Móvil y evidencia visual.** Con viewport 390 × 844 (capturas de área visible 375 × 812), se inspeccionaron controles y botones, textos y errores. El documento tenía 375 px de ancho frente a innerWidth 390; el contenedor de tabla, 351 px, y su contenido, 760 px. Se pasó de scrollLeft 0 a 409 con teclado y se vieron las columnas finales, sin provocar desplazamiento horizontal de la página. La revisión cubre este ancho y navegador; no certifica todos los dispositivos.

Se corrigió una captura inicial que mostraba Inicio. La captura de /tournaments con sesión real de Administrador mostró tres filas QA119 y la anónima mostró dos filas sin Cancelados. Se inspeccionaron ambas capturas y se contrastaron con el DOM. Se convirtieron de JPEG a PNG sin recortes ni reescalado.

**Cierre y uso de IA.** Codex preparó la instrumentación temporal, ejecutó las comprobaciones y corrigió la evidencia visual. No se detectó un defecto de implementación. Se detuvieron proxy e instancia temporal 5194, se restauró la API directa en 5193 y el viewport habitual y se cerró la sesión Administrador de la prueba. No se repitieron builds/suites por ser un cierre documental; enlaces locales, imágenes, alcance y whitespace comprobados. Los tres escenarios solicitados tienen evidencia; la aceptación humana del incremento sigue pendiente y no se inicia detalle ni otro ticket. **Cierre:** Manuel aprobó el PR #56 el 8/11.

## 2026-11-06 — Detalle público y composición futura (OD2-119, incremento 2)

**Base y problema.** Se continúa en feature/OD2-119-consulta-torneos desde c0e5fbb, con índice/árbol limpios e incremento 1 aceptado internamente por el coordinador. Faltaba el detalle público enlazado al listado y una frontera de composición para futuros consumidores. Se contrastaron DTOs/especificación y respuestas reales, además de TournamentDetailResponse y TournamentStatus en develop remoto en lectura. La regla ELO de torneo y Suspended/motivo siguen ausentes de ese contrato; no se agregan valores supuestos.

**Alternativas y decisión.** Se consideró concentrar consulta/presentación/acciones futuras en un componente o separar el contenedor HTTP de una vista con input tipado. Se eligieron TournamentDetailComponent y TournamentOverviewComponent: el primero observa el id, valida, consulta y controla el ciclo de vida; el segundo recibe el detalle completo y presenta generales, obligatorias y Accepted. No se añade un framework de extensiones ni componentes sin comportamiento. Los futuros hijos recibirán datos del mismo objeto y emitirán updated tras confirmar su escritura; el contenedor invocará load(). La [guía frontend](../frontend/README.md) concreta entradas y responsabilidades por consumidor. No hay acciones productivas de inscripción, obligatorias, rondas, suspensión o cuadro en este incremento.

**Contrato conservado.** TournamentDetail extiende el resumen y reutiliza Skill; se tipan players con Accepted/Eliminated y rounds/battles/participants/winnerId conforme a los DTOs. El objeto recibido no elimina ni transforma eliminados o rondas. La proyección de la vista incluye solo Accepted, usa el Elo actual de players y muestra el conteo acceptedRegistrations del servidor. EloBefore pertenece a la fotografía histórica de cada batalla y se conserva separado. El cuadro completo queda disponible para OD2-129 sin consultas por batalla. Las fechas siguen siendo strings de calendario ISO, sin conversión de zona. Las obligatorias inactivas históricas se muestran expresamente.

**Navegación y fallos.** Los enlaces del nombre llevan los filtros aplicados del listado como query params; el enlace de regreso toma esas claves de la URL y sobrevive a recarga o navegación directa. Se descartó guardarlos solo en memoria/history.state. El contenedor observa paramMap, rechaza ids no enteros positivos o mayores a Int32, limpia datos anteriores y desuscribe solicitudes al cambiar de id, reintentar o destruirse. Se distingue carga, id inválido, 404 y error con reintento; los interceptores muestran los rechazos centrales. No se hace una consulta alternativa para descubrir si un 404 anónimo corresponde a Cancelled.

**Evidencia de API/UI real.** Se reutilizaron FarmeORT y QA119, sin recrear bases ni tocar FarmeORT_Dev_JMC. Alfa verificó obligatoria histórica inactiva y un Accepted; Gamma, colecciones vacías. Acceso al detalle poblado aprobado como anónimo/Jugador/Organizador/Administrador. Beta devolvió 404 al anónimo y mostró Cancelado con los tres perfiles autenticados. Un id inexistente usa el mismo tipo de 404; abc muestra rechazo local. Se comprobaron enlace desde listado, recarga de detalle y regreso conservando filtros aplicados. Detener/restablecer la API y Reintentar recuperó Alfa sin perder URL/filtros.

Se crearon por API datos adicionales identificados QA119DETALLE (id 4), preservando los anteriores: cuatro jugadores, tres skills, una ronda con dos batallas y fallo de una de ellas. El GET real devolvió tres Accepted, un Eliminated, una batalla Finished con winnerId y otra Pending con ganador nulo. La vista mostró los tres aceptados y ELO actual 1216 del ganador, frente a eloBefore 1200; no presentó al eliminado como aceptado. La creación/resolución se usó solo para preparar datos de QA, sin implementar acciones frontend de otros tickets.

**Verificación dirigida de reutilización.** Un arnés Node temporal ignorado compiló la clase real del contenedor e instanció una sola copia con ActivatedRoute controlado y un adaptador Observable de GET reales. Emisiones 1→3→4 verificaron sustitución/cancelación; 0/-1/abc/fuera de Int32 no consultaron; destruir canceló la solicitud pendiente. El modelo conservó Eliminated, ronda, dos batallas y ganador. La comprobación usó una ruta controlada y un adaptador HTTP. La navegación del Router y el HttpClient del navegador se observaron en el recorrido de la interfaz. El recorrido UI y este arnés son evidencia distinta; no se atribuyen tests TDD ni respuestas simuladas a los GET.

**Calidad y límites.** Build productivo aprobado (541,51 kB iniciales), Prettier y whitespace comprobados, sin ejecutar suites backend. En viewport emulado 390 × 844, ancho de documento 375, sin overflow general: enlace, textos, obligatoria y tabla legibles. Se guardaron y abrieron cuatro PNG del detalle como Administrador, de Alfa como anónimo y de las secciones general y jugadores en móvil, con conversión de formato sin recorte/reescalado. No es una prueba en teléfono físico ni en todas las condiciones de red. Logs del navegador consultados sin errores/advertencias registrados; viewport restaurado y sesión Administrador cerrada. ELO de torneo y suspensión requieren sus contratos; no se implementan ahora. La aceptación del incremento 2 y el resto de OD2-119 siguen pendientes.

**Uso de IA.** Codex implementó modelos, carga/presentación y enlaces, propuso la frontera de input/updated y preparó/verificó datos reales y el arnés dirigido. Se reutilizaron las convenciones existentes y se mantuvieron las acciones futuras fuera del código entregado; el TDD frontend no es obligatorio y no se inventan commits rojo/verde.

## 2026-11-06 — Regla del torneo y K vigente al fallar (OD2-102)

**Problema.** El punto de extensión del Ob1 permitía sustituir la fórmula mediante IEloCalculator, pero StandardEloCalculator fijaba K = 32. El Ob2 exige asignar una regla a cada torneo y permitir que su K cambie en ejecución, incluso con torneos En curso; los fallos ya registrados deben conservar el ELO calculado.

**Alternativas.** Copiar el K al torneo simplifica la lectura, pero congela el valor y contradice la aclaración del foro del 20/10. Crear una calculadora distinta por cada nombre/K mezcla datos administrables con algoritmos y obliga a registrar clases para altas que deben ocurrir en ejecución. Se conserva una calculadora para la fórmula y se referencia una entidad EloRule compartida por los torneos.

**Decisión y justificación.** Tournament guarda EloRuleId y su navegación EloRule, sin duplicar K. POST y PUT /tournaments exigen eloRuleId positivo; un id bien formado que no existe responde 404 EloRuleNotFound. La regla se resuelve antes de modificar el agregado para que un rechazo no deje cambios parciales, y EnsureIsOpen mantiene la prohibición de reasignarla después de empezar. Listado, detalle y escrituras devuelven eloRule con id, name y kFactor actuales. La regla Estándar se asigna únicamente a los torneos anteriores mediante la migración; no es un default para altas nuevas ni se sobrescriben su nombre o K si el Administrador ya los modificó. Esta decisión aplica el supuesto D2 de aclaraciones-foro-ob2.md y la respuesta posterior del 20/10, que prima sobre el D2 todavía pendiente del plan inicial.

**Evolución del punto de extensión.** IEloCalculator.Calculate recibe winnerElo, loserElo y kFactor. BattleService toma el K de la regla cargada al resolver la batalla y lo entrega a Battle.Resolve junto con la función de cálculo; el dominio mantiene su independencia de IBusinessLogic. StandardEloCalculator usa ese parámetro con la misma fórmula, redondeo y piso del Ob1. BattleParticipant materializa eloBefore/eloAfter al fallar: cambiar luego K no ejecuta ninguna actualización del historial. K = 0 no requiere otra estrategia ni un caso especial en ranking: el cálculo conserva ELO y el fallo guarda ganador, eliminación y estado Finished; el ranking deriva victorias/derrotas de esas batallas.

**Persistencia.** La relación es obligatoria y con borrado restringido. La consulta del agregado carga EloRule para la respuesta y el fallo. Guardar un torneo debe tratar esa entidad compartida como referencia, evitando que Update del grafo vuelva a escribir un nombre/K obsoleto. El token de concurrencia del torneo y los de los usuarios se mantienen, con el conflicto 409 ya definido en OD2-96.

**Conceptos del curso.** DIP e inyección por interfaz para sustituir la fórmula sin acoplar Battle al assembly de servicios; OCP para agregar algoritmos y parametrización para administrar K sin crear clases; SRP entre configuración, cálculo y resolución; ORM, Code First, clave foránea y carga anticipada (Include) del agregado con EF Core; patrón Repository; encapsulación de transiciones y consistencia del agregado; TDD rojo/verde e historial de resultados materializados.

**Evidencia y entregables.** El contrato está en especificacion-api.md §§3.6, 3.13 y 3.15. Postman actualiza los creadores/modificadores de torneos, cubre los rechazos del nuevo campo y reutiliza el flujo de batallas: primera resolución con K = 48, cambio a K = 0, siguiente resolución sin variación, ranking con victoria/derrota e historia anterior conservada. El seed SQL referencia la regla 1 en ambos torneos. Newman ejecutó las diez carpetas de la colección excepto Demo video, contra la API local en el puerto 5293 y una base nueva instalada con el script vacío: 553 requests y 1492 assertions, cero fallos. Incluye los doce rechazos de eloRuleId, K = 48 con variación ±24, cambio a K = 0 con ELO intacto, conteo de victoria/derrota y preservación del primer fallo. Demo video depende del seed del Ob1 y no formó parte de esta corrida; ese seed se validó por separado en SQL Server.

**Verificación de código.** Suite completa dotnet con cobertura: 1166 tests aprobados, cero fallos. La combinación de los cuatro reportes alcanza 100 % de líneas en las diez clases modificadas (Battle, Tournament, sus dos servicios, StandardEloCalculator, TournamentRepository y los cuatro DTOs de torneos); las migraciones quedan excluidas según .runsettings. Build Release, dotnet format y ng build aprobados. Los ciclos TDD y sus resultados dirigidos permanecen en los commits del PR, sin aplastarlos.

**Diagrama.** La fuente secuencia-fallar-batalla.asta se editó con la API nativa de Astah y su PNG se exportó con astah-command. Se verificaron la reapertura y las firmas con K, se retiraron el loop y la referencia a IUserRepository que dejaron de existir con OD2-96, y se inspeccionó la exportación sin recortes.

**Verificación SQL Server.** Los scripts vacía y con datos se regeneraron desde las migraciones y se instalaron en bases nuevas independientes mediante la receta sqlcmd existente, sin -I. El encabezado fija QUOTED_IDENTIFIER ON para el índice filtrado de inscripciones. Se reprodujo el error 207 del backfill estático en el mismo batch que ALTER ADD; el UPDATE dinámico con EXEC compila después de agregar la columna y permite tanto Database.Migrate como el script de entrega. La actualización conservó las 12 tablas de datos previos y la regla 1 renombrada/con K editado; el esquema final exige la FK no nula y sin default. El seed conservó sus cantidades, ambas FK = 1 y los ELO históricos 1216/1184. Estas comprobaciones usaron exclusivamente bases desechables, sin alterar instalaciones existentes.

**Propuesto por IA.** Codex implementó la adaptación siguiendo el diseño definido en OD2-102 y la aclaración vigente del foro. Se conserva IEloCalculator y se descartan la copia de K y una jerarquía de clases por regla. La revisión de Ciapessoni y Rodríguez sigue siendo la aceptación del PR requerida por el equipo. **Cierre:** Ciapessoni aprobó el PR #54 el 6/11; fue la única review del PR.

## 2026-11-06 — Importar skills: un camino de alta por skill y fuente ilegible como 400 (OD2-105)

**Problema:** el Administrador elige un importador, completa sus parámetros e importa al catálogo. Las skills pasan por las validaciones del alta de 2.2, se crean activas, cada una queda auditada con el importador usado y la operación no es todo o nada. Quedaban tres decisiones: por dónde pasa cada skill para no duplicar reglas, qué responde una fuente que no se puede leer y cómo se entera la aplicación de ese fallo, si el plugin de un tercero no puede referenciar `FarmeORT.Exceptions`.

**Alternativas:**
- Alta de cada skill: (a) un método nuevo de `SkillService` que recibe valores, abre la transacción, construye la `Skill`, guarda y audita; (b) una transacción alrededor de todo el lote; (c) que el servicio de importación repita el chequeo de duplicados y llame al repositorio y al logger.
- Fuente ilegible: (a) 400; (b) 409.
- Cómo se detecta: (a) una excepción propia en el contrato, `SkillImportSourceException`; (b) capturar en el servicio una lista de excepciones de .NET (`IOException`, `JsonException`, `XmlException`…); (c) capturar `Exception` alrededor de `Import` y responder siempre 400.

**Decisión y justificación:**
- **Alta, (a).** Es el camino que la convención de OD2-112 ya describía: `ISkillService.Create(SkillCreation, User, string? importerName)` es dueño de `Execute` por skill, construye la entidad dentro del delegado, valida con `Skill` y con `EnsureCodeIsAvailable`, y hace un solo `Record`. (b) contradice la letra, porque un rechazo revertiría las anteriores. (c) duplica reglas y deja dos lugares para mantener. `Create(Skill)` queda para el alta manual, sin auditar, hasta OD2-113, que la pasa a este camino con `importerName` nulo: la rama de esa descripción ya está probada para que ese ticket no toque esta lógica.
- **Fuente ilegible, 400 `SkillImportSourceUnreadable`.** Con la frontera del capítulo 2 de la especificación, un 400 se corrige cambiando el request y un 409 cambiando el estado del sistema. Acá se corrige el argumento enviado y no hay ninguna entidad en un estado que lo impida. Hereda de `ValidationException`, así que el `ExceptionFilter` no cambia.
- **Detección, (a).** `SkillImportSourceException` se suma a `FarmeORT.SkillImporters.Abstractions`, y su mensaje es lo que ve el Administrador, con lo que no se filtran rutas internas ni detalles de un parser. (b) obliga a `BusinessLogic` a conocer los formatos y rompe OCP: un importador YAML daría 500 hasta tocar ese código. (c) esconde como 400 los errores de programación del plugin. Cualquier otra excepción de `Import` sube, responde 500 y queda en el log. Es un cambio aditivo del contrato de OD2-104, antes de que existan importadores reales (OD2-106).
- **Rechazo por skill.** El `catch` va afuera de `Create`, solo para `ValidationException` y `BusinessRuleException`: cuando llega, `Execute` ya revirtió esa skill y limpió el contexto. Otro fallo no es un rechazo y corta el lote, como pide OD2-112: la skill en curso se revierte, las anteriores quedan y responde 500. Eso incluye el caso de dos importaciones simultáneas con el mismo código que chocan en el índice único, igual que en el alta manual. El duplicado dentro de la fuente no necesita código: la anterior ya está confirmada cuando llega la siguiente.
- **Texto a valores.** `ImportedSkill` trae todo como texto. La categoría se compara contra los nombres del enum y no con `Enum.TryParse`, que acepta `"1"` y `"Gestual, Vocal"` (combinación que da `Baile`). Lo que no se reconoce llega nulo a `Skill`, que rechaza con su mensaje: las reglas siguen en un solo lugar.
- **El plugin es código de terceros.** Un elemento nulo se rechaza como una skill sin datos y una lista nula no importa nada. El nombre del importador se compara exacto y el que se audita es `importer.Name`, no el texto de la URL. Si dos plugins declaran el mismo nombre gana el primero que devuelve el proveedor.

**Conceptos del curso:** SRP (`SkillImportService` orquesta, `SkillService` da de alta, el importador solo traduce la fuente); DIP y OCP (un importador nuevo es una dll, sin tocar la aplicación); plugin por reflection detrás de una abstracción; unidad de trabajo por skill; frontera 400/409; inyección por interfaz.

**Evidencia:** rama `feature/OD2-105-importar-skills`. Ciclos rojo/verde en `SkillServiceTests` (5), `SkillImportServiceTests` (9), `SkillImporterModelsTests` (2), `SkillImportersControllerTests` (2) y `SkillImporterIntegrationTests` (2: 401 y 403 en los dos endpoints, y el flujo parcial con skills activas y auditadas). De cobertura: motivo del dominio en el alta por valores, fallo que corta el lote, casos de categoría y dificultad, error del plugin que sube, listado y rechazos HTTP. `SkillImportPersistenceTests` usa `TransactionRunner` real sobre SQLite: cada skill confirma con su registro, las rechazadas no dejan nada, y un fallo de auditoría revierte esa skill, conserva las anteriores y corta el lote. Suite completa: 1210 tests, cero fallos; 100 % de líneas en las clases nuevas con lógica y en `SkillService`. No hay migración: el modelo no cambió. Diagrama: `secuencia-importar-skills.asta`, generado con la API de Astah, y su exportación `.png`.

Verificado de punta a punta contra SQL Server (LocalDB, base descartable) con un importador de prueba compilado aparte y copiado a `Plugins/`, que no se commitea: 2 skills importadas, 4 rechazadas con su motivo, 2 registros en `AuditLogs` con el importador y el apodo del administrador; al borrar la dll con la API corriendo, el importador desapareció del listado. Postman: carpeta `skill-importers` (12 requests, 30 aserciones con el importador de prueba; sin plugins se saltean los 4 casos que lo necesitan y quedan 8 requests y 18 aserciones). Todas las carpetas menos `Demo video`: 561 requests, 1510 aserciones, 0 fallas. `Demo video` no quedó verificada: necesita la base con datos (`Datos/README.md`) y sobre la base recién migrada falla desde sus inscripciones de `jugador5`–`jugador8`; no se corrió contra la base con datos. El camino feliz con importadores reales queda para OD2-106, que agrega los archivos de ejemplo.

**Propuesto por IA:** sí. Claude Code implementó el ticket siguiendo la convención de OD2-112 y propuso 400 para la fuente ilegible, la excepción en el contrato (en vez de capturar excepciones de .NET) y comparar la categoría por nombre. Queda a revisión de Ciapessoni, 2.º dueño. **Cierre:** Ciapessoni aprobó el PR #55 el 6/11 (22:38 de Uruguay; en UTC ya era 7/11). Un revisor automático señaló el riesgo de `Enum.TryParse` y de filtrar mensajes del plugin; se aceptó y se resolvió como arriba.

## 2026-11-06 — Auditoría de skills manuales (OD2-113, incremento A)

**Base y alcance.** Rama feature/OD2-113-auditoria-registro desde develop b8dd6f5, revalidado mediante fetch sin avances nuevos ni trabajo113 previo. Se conserva119 en1985724/PR56, sin arrastrar sus commits exclusivos. Solo alta/modificación/activar-desactivar de skills; torneos, obligatorias, suspensión, consulta114 y pantalla115 quedan fuera. El cierre global y diagrama113 corresponden al incrementoC.

**Decisión y alternativas.** Se reutiliza Create(SkillCreation, User, importerName:null) de105 para el POST manual en vez de agregar Execute/Record en el controller. Se retira Create(Skill) al no quedar consumidores legítimos. Update y SetActive requieren User del AuthenticatedUserContext. El JSON no decide responsable y no cambian contratos HTTP, permisos o mensajes. No se crean interceptores ni se modifica el mecanismo112. Importación mantiene el único camino de creación y un registro con su importador.

**Atomicidad y snapshot.** Cada operación abre un Execute antes de modificar entidades persistentes, con repositorio y logger en el contexto compartido. La modificación captura descripciones escalares de Code/Name/Description/Category/Difficulty antes de ReplaceAttributes; no guarda una referencia mutable como snapshot. Cada cambio efectivo genera un Record con antes/después y actor histórico. Se descartó auditar solicitudes redundantes como cambios: por acuerdo técnico del incremento, no respuesta docente, PUT idéntico y PATCH al estado actual siguen exitosos/idempotentes sin evento ficticio. Se conserva el Update del repositorio y su SaveChanges vigente dentro de la transacción. Conceptos: composición de casos de uso, responsabilidad de transacción, consistencia atómica y propagación explícita del actor.

**TDD real.** Un TestMethod por commit rojo: 2dbf54a falló funcionalmente porque el POST devolvía201 pero no había registro; 27bf2aa conectó el camino105 y pasó. d06a961 falló por cero llamadas Record al modificar; a2d84a4 agregó diferencias y transacción y pasó. 07d93a1 falló por ausencia de Record al desactivar; 6fdae71 agregó transición atómica y pasó. b6d7f7c adaptó firmas/consumidores mecánicamente, sin atribuir rojo a compilación; c1f1837 retiró el camino legado y agregó cobertura de idempotencia ya verde. c233277 agregó cobertura relacional ya verde; 0c95838 agregó permisos, responsable, duplicados y adaptación de formato, sin rojo inventado. No se reescribe historia.

**Pruebas.** SkillAuditIntegrationTests verifica actor real autenticado aunque el JSON intente otro id, un registro por alta/cambio, antes/después comprobable, PATCH repetidos, PUT sin cambios, rechazos400/409 y401/403 sin auditoría. Se conserva regresión de SkillImporterIntegrationTests y SkillImportPersistenceTests. Los dobles de API solo prueban contrato/DI. SkillOperationsCommitOrRollbackWithTheirAudit usa TransactionRunner/AuditLogger/repositorios reales, SQLite relacional y contexto de lectura independiente: seis escenarios (alta/modificación/estado, éxito/fallo), con trigger que rechaza INSERT AuditLogs después del SaveChanges de negocio. DbUpdateException se propaga; no queda alta/cambio ni registro, transacción inactiva y tracker limpio en fallos. No certifica SQL Server.

**Verificación final.** Suite completa Release con cobertura:1225 aprobadas (Domain233, DataAccess153, BusinessLogic437, WebApi402), cero fallas/omitidas. Unión de líneas Cobertura:SkillService78/78 y SkillsController9/9,100%, cubriendo todas las líneas nuevas y superando90%. Build Release aislado aprobado,22 advertencias (NU1902/NU1903 repetidas en restore/build y dos CS8602 existentes), cero errores. El primer build en salida habitual falló por binarios bloqueados por API existente; su ejecución posterior con no-build no se usa como evidencia del código nuevo. Se recompiló y ejecutó todo con --artifacts-path tests/FarmeORT.BusinessLogic.Tests/TestResults/113-artifacts, sin detener esa API ni tocar bases. Resultados definitivos y TRX/Cobertura en TestResults/113-final; logs113-release-isolated.log y113-final.log. Formato aplicado a archivos afectados y verificación global aprobada con aviso de carga del workspace; whitespace aprobado. Sin migraciones, bases existentes, push, PR ni Jira.

**IA y pendientes.** Codex asistió en integración del actor, diferencias escalares, pruebas y verificación; se aceptó reutilizar105 y transacción112, rechazando auditoría duplicada y eventos ficticios. Pendiente revisión humana de113-A; no se inicia113-B. **Cierre:** el incremento entró en el PR #57, que revisó Manuel: pidió cambios el 7/11 y lo aprobó el 8/11. La documentación/diagrama global y evidencia complementaria de cierre se consolidarán en113-C, sin declarar aquí cerrado todo el ticket.


## 2026-11-07 — Auditoría de torneos (OD2-113, incremento B)

**Alcance y actores.** Desde el incremento A aceptado internamente (a3c5d42), develop sigue en b8dd6f5 y la rama119 se conserva en 1985724. El alta y el PUT pasan el User autenticado del Administrador; el Organizador asignado no se usa como responsable. PATCH conserva el actor y permisos vigentes: Administrador para cancelar, Organizador dueño para finalizar. RoundsController pasa el User completo y RoundService mantiene la comprobación con su Id. No se cambian JSON, autorizaciones ni el mecanismo112.

**Decisiones y alternativas.** Los servicios coordinadores ejecutan un solo Execute antes de mutar, guardan el agregado y llaman Record en el mismo scope/contexto. En alta se usa el Id que devuelve el repositorio. En edición se construyen las diferencias antes de sustituir atributos, con etiquetas en español y nombres/ids de las reglas ELO. El PUT idéntico conserva su guardado y respuesta sin evento ficticio, según el acuerdo técnico de A. La finalización y cancelación reutilizan las transiciones del dominio y describen estado anterior/nuevo. La primera ronda registra Abierto → En curso; una posterior no registra otro inicio. Se descartaron interceptores genéricos, transacciones en controladores y capturar referencias mutables como historial.

**Concurrencia.** Ronda y cambios de estado conservan la versión leída del agregado antes del límite de escritura; el guardado valida su token. En SQLite, intercalar otro escritor desde SavingChanges después de abrir la transacción ya no reproduce el escenario buscado. El arnés de prueba lo intercala tras la lectura del perdedor y antes de BEGIN. Ambos escritores usan contextos y repositorios reales, y el perdedor obtiene ConcurrentModificationException. Se conservan los asserts del token, rondas, participantes, campeón y ELO del ganador. No se cambia el filtro HTTP ni la traducción de OD2-96.

**TDD funcional.** Cada rojo agregó un TestMethod; las adaptaciones mecánicas se registraron en 3a1e29f. Alta: 890f5cb → 0e504e2; edición/ELO: 20c1add → 0d0c2ad; cancelación: 631b7ff → 90638b8; finalización: 126876c → e73daaf; primera ronda: a702451 → 6232525. Los rojos fueron por registro ausente tras operaciones exitosas (finalización: cero llamadas a Record); los verdes dirigidos aprobaron. cd7d476 adapta la intercalación y 28f6e9a añade cobertura relacional y de API ya verde. No se reconstruyó historia ni se atribuyó un rojo a errores de compilación.

**Evidencia relacional.** Cinco escenarios con TransactionRunner, logger y repositorios EF reales: alta, edición incluida regla ELO, cancelación de inscripciones/batallas, finalización con campeón y primera ronda con participantes. Una consulta SQL dentro de la transacción verifica el guardado de negocio; un trigger SQLite rechaza INSERT en AuditLogs; se propaga DbUpdateException y otro contexto verifica el estado original, sin cambios parciales ni auditoría extra. El recorrido de dos rondas y finalización confirma exactamente dos eventos: inicio y finalización. Las pruebas API con repositorios en memoria comprueban actor, rechazo y contrato, no rollback relacional.

**Verificación final.** La primera suite Release detectó el mismo intercalado tardío en la prueba HTTP: el 409 era correcto, pero el cambio ganador quedaba incluido en el rollback de la conexión compartida. 7f9a738 mueve solo ese callback a TransactionStarting y comprueba el nombre/token ganador, el cuerpo del 409 y ausencia de auditoría. Las cuatro pruebas HTTP de persistencia y las regresiones de dos escritores aprobaron. 85a3413 centraliza el formato de diferencias y estados sin cambiar comportamiento.

Release final en salida aislada: cero errores y 12 advertencias existentes (NU1902/NU1903 de Pkcs y dos CS8602). Suite completa: 1.235 aprobadas (233 Domain, 153 DataAccess, 444 BusinessLogic, 405 WebApi), sin fallas ni omisiones. Unión Cobertura con el diff de a3c5d42: 89/90 líneas ejecutables nuevas, 98,89%; RoundService 39/39, TournamentService 131/131 y descripciones 23/24 (fallback para estado desconocido sin cubrir). Controladores 5/5 y 15/15. Formato verificado con el aviso existente de carga del workspace, y whitespace aprobado. Evidencia local ignorada en TestResults/113-b-complete y logs 113-b-release-complete.log, 113-b-complete.log y 113-b-*-[red/green]. Se conservaron los artefactos de A moviendo su salida generada a TestResults/113-artifacts-A: dentro del proyecto de pruebas, los .cs generados entraban al glob de compilación normal.

**Uso de IA y límites.** Codex asistió en la propagación del actor, la separación de diferencias/transiciones y las pruebas. Se adoptó la intercalación previa a BEGIN para preservar el conflicto real sin modificar el runner productivo. No se ejecutó SQL Server ni se cambió el esquema. Obligatorias y diagrama/cierre se reservan para 113-C; suspensión/reanudación corresponden a109 y consulta/pantalla a114/115. El incremento queda pendiente de revisión interna. **Cierre:** Manuel aprobó el PR #57 el 8/11.


## 2026-11-07 — Cierre de auditoría de skills y torneos (OD2-113-C)

**Alcance confirmado.** El corte parte de 69fa7f6 con A y B aceptados internamente. Develop remoto sigue en b8dd6f5. [OD2-113](https://manuelgarciaconde.atlassian.net/browse/OD2-113) condiciona el registro de obligatorias a la respuesta del foro. [OD2-89](https://manuelgarciaconde.atlassian.net/browse/OD2-89) contiene la pregunta y figura Finalizada, pero su descripción no documenta la respuesta. El archivo de aclaraciones citado no está en las fuentes locales consultadas. Los acuerdos locales registran una propuesta de incluir cambios efectivos, sin decisión aprobada sobre obligatorias. Queda pendiente confirmar el criterio antes de declarar cumplido el alcance completo. **Cierre:** el criterio sobre las obligatorias se acordó en la review del PR #57, que Manuel aprobó el 8/11. [Matriz de operaciones, actores, eventos y pruebas](especificacion-api.md#317-registro-de-auditoría).

**Textos y TDD.** Se conservaron los valores históricos de cada cambio y se tradujeron las etiquetas a Código, Nombre, Descripción, Categoría y Dificultad. El estado se describe como Activa → Inactiva o Inactiva → Activa. d8f9f54 exigió el texto español en una prueba de API y falló por recibir Name. ab86701 aplicó el cambio y aprobó 56 pruebas dirigidas. La decisión afecta la descripción de registros nuevos y conserva los contratos HTTP y el esquema. Se descartó reescribir las descripciones ya persistidas.

**Diagramas.** Se revisó la exportación de clases de OD2-151. Las relaciones internas del mecanismo coinciden con el código. Su nota sobre servicios sin integrar está desfasada. Se actualizaron las dependencias de controllers, servicios y repositorios en la guía de clases. La secuencia de cancelación documenta autenticación, validación, transacción, guardado, auditoría y propagación del fallo. El entorno carece de Astah. Quedan pendientes la fuente y el PNG de secuencia y trasladar a Astah las relaciones y la nota de integración de clases. El flujo editable en Markdown sirve de referencia para completar esos artefactos. [Clases y consumidores](diagramas/clases-auditoria.md) · [Secuencia](diagramas/secuencia-auditoria-torneo.png).

**SQL Server y Newman.** Se instaló el esquema vigente de 14 migraciones en la base desechable FarmeORT_QA113C_20261107_c32c3f4d mediante el script de base vacía. API Release en 127.0.0.1:5213 con conexión explícita a esa base. Newman 6.2.3 ejecutó las carpetas skills, tournaments y rounds de la colección existente, con 236 solicitudes y 666 aserciones, cero fallos. SQL Server conservó 20 registros Skill y 16 Tournament de esos recorridos. La skill de control dejó exactamente alta, edición, desactivación y activación con actor correcto y UTC. PUT idéntico, PATCH repetidos y alta duplicada no agregaron eventos.

Una restricción CHECK temporal con función de lectura del estado guardado rechazó el INSERT de auditoría solo después de observar la edición de skill o la cancelación con sus cuatro inscripciones y dos batallas. El log registró CK_QA113C_AuditAfterBusiness y ambas peticiones devolvieron 500/InternalServerError. Lecturas posteriores confirmaron nombre y cuatro logs previos de la skill, y estado, token, cuatro inscripciones aceptadas, dos batallas pendientes y logs previos del torneo. Se retiraron los objetos temporales y se detuvo la API de QA. Se conserva la base identificada para revisión. El intento inicial con trigger produjo 500, pero la prueba concluyente de SQL Server es la restricción con causa verificada. La evidencia de los demás casos de rollback corresponde a SQLite. Logs y resultados en TestResults/113-c-*.

**Verificación final y uso de IA.** Release aislado aprobado con cero errores y 22 advertencias de paquetes y nulabilidad. Suite completa con cobertura, 1.235 aprobadas y cero fallas u omisiones. Líneas ejecutables nuevas de C, 7/7. Diff productivo de todo OD2-113 desde develop, 129/130 (99,23%). Formato verificado con aviso de carga del workspace y whitespace aprobado. Codex asistió en el contraste de fuentes, el cambio de etiquetas y el diseño de la prueba de rollback. Se adoptó una restricción temporal que verifica el estado de negocio y permite atribuir el fallo al INSERT de auditoría. Queda pendiente la revisión interna y la decisión del equipo sobre obligatorias y los artefactos Astah antes de publicar. **Cierre:** se resolvieron en la review del PR #57, aprobado el 8/11, y en la entrada «Diagramas de auditoría en Astah (OD2-113)».

## 2026-11-08 — Corrección local de review de OD2-113, PR #57

**Fuente y alcance.** La review establece el acuerdo del equipo de que modificar las skills obligatorias cuenta como modificación auditada. Sustituye la decisión pendiente registrada en el cierre 113-C del 07/11. No se encontró `aclaraciones-foro-ob2.md` §5 en el workspace; no se atribuye el acuerdo al docente. Los cambios se subieron después al PR #57.

**Decisión y fundamento.** `SetMandatorySkills` reutiliza `ITransactionRunner.Execute`: carga, validaciones, captura anterior, mutación, persistencia y `IAuditLogger.Record` pertenecen a una operación atómica. El responsable es el Organizador autenticado recibido por el método; se conserva la autorización por dueño y los rechazos vigentes. Se materializan los códigos anteriores antes de asignar `RequiredSkillIds`. Agregar, reemplazar y quitar todas muestran antes → después, con `ninguna` para un extremo vacío. El contrato define un conjunto de 0–2 skills únicas, sin prioridad por orden: `SetEquals` detecta cambio de pertenencia; una solicitud idéntica o una permutación válida conserva respuesta, orden y guardado existentes pero no crea un evento ficticio. Se descartó auditar cada PUT sin distinguir cambios efectivos.

**Ajustes de diseño.** El DTO `SkillRequest.ToCreation()` conserva los campos nullable y evita el mapeo inline en el controller. Ambos controllers ubican `CurrentUser` al final y `SkillService.SetActive` usa llaves. La reasignación de Organizador muestra `nickname (#id)` de ambos valores; el anterior se consulta incluyendo baja lógica. Los helpers genéricos de comparación eran equivalentes: se extrajo únicamente `AuditDescription.AddChange<T>`, preservando igualdad, etiquetas, comillas y flecha. Los formatos específicos de ELO, estados y obligatorias se conservaron. Conceptos: responsabilidad única, separación por capas, transacción como unidad de trabajo y snapshot histórico por valores.

**TDD y regresión ejecutados en esta corrección.** Cuatro ciclos rojo/verde reales: actor/códigos de obligatorias, Organizador anterior eliminado, eliminación de todas y mapeo DTO con valores/faltantes (un TestMethod por rojo; para el DTO, firma con cuerpo pendiente que falla funcionalmente). Se añadieron como cobertura, sin etiquetarlos como rojos, los casos ya satisfechos de alta, conjunto idéntico/reordenado, rechazos sin registro y commit/rollback relacional. Se mantuvieron las regresiones de concurrencia. La suite completa Release con XPlat/Cobertura aprobó **1.245/1.245**: Domain 233, DataAccess 153, BusinessLogic 452, WebApi 407; cero fallas y omitidas. Cobertura de líneas combinada por archivo/línea: TournamentService 151/151, SkillService 82/82, TournamentAuditDescription 19/20 (95%), AuditDescription 3/3, SkillRequest 15/15, SkillsController 9/9; TournamentsController sin cambios productivos, 15/15. Build Release: cero errores y diez avisos de paquetes preexistentes. Formato aplicado y verificado (exit 0, aviso de carga de workspace).

**API y persistencia ejecutadas ahora.** WebApplicationFactory comprueba actor de sesión, alta/retiro de obligatorias, respuesta, idempotencia y rechazos 400/403 sin eventos; usa repositorios en memoria y no acredita rollback. La prueba SQLite usa el runner, logger y repositorios reales: un trigger rechaza el INSERT de auditoría, y otro contexto verifica que tampoco persiste la nueva lista de obligatorias. También pasa el commit normal con actor, nickname y descripción.

En SQL Server se creó una base QA aislada para esta corrección y se aplicaron las migraciones vigentes. La API real verificó agregar, ampliar, repetir, reordenar y vaciar el conjunto. Para el rollback se instaló temporalmente una restricción de AuditLogs con función que rechaza únicamente al observar ya guardada la nueva lista del torneo. Se comprobó HTTP 500, error SQL de ese INSERT y lectura independiente con lista/token y conteo de eventos anteriores intactos. La restricción y función se retiraron. Newman ejecutó la carpeta tournaments contra esa API: 104 solicitudes, 305 aserciones, cero fallos. Un primer intento usó baseUrl sin /api/v1 y falló con 404; se corrigió la variable y se ejecutó de nuevo. La API se detuvo al terminar. La base QA se retiene para revisión; las rutas de evidencias locales se registran en PROGRESO. Los resultados de SQL Server/colecciones de 113-C siguen siendo evidencia histórica, distinta de esta ejecución.

**Diagramas y DoD pendientes.** No se encontró Astah en PATH, ubicaciones de instalación consultadas ni aplicaciones registradas. Se conservaron los binarios existentes `docs/diagramas/clases-auditoria.asta` y `docs/diagramas/clases-auditoria.png`. La [guía de clases](diagramas/clases-auditoria.md) especifica operaciones, dependencias y notas a incorporar; el guion de secuencia (retirado al generar el `.asta`, ver la entrada siguiente) detallaba actor, validaciones, BEGIN, guardado, Record, commit y caminos de rollback. Falta actualizar las dos piezas de clases y producir `docs/diagramas/secuencia-auditoria-torneo.asta` con su PNG homónimo en un equipo con Astah. Los Markdown no son fuentes Astah ni completan ese DoD. Aceptación interna pendiente.

**Uso significativo de IA.** Codex asistió en diseño de tests, implementación, comparación de helpers, comprobaciones y documentación. Se adoptaron comparación por conjunto, snapshot previo y extracción mínima por coherencia con el contrato y las pruebas; se descartó generar un artefacto sustituto y presentarlo como fuente Astah. La aceptación del código y de las decisiones sigue a cargo del equipo; esta ejecución no constituye revisión formal del PR.

## 2026-11-08 — Diagramas de auditoría en Astah (OD2-113)

**Problema.** El ítem 4 del DoD de OD2-113 pide el diagrama de secuencia de una operación auditada, y la regla de `docs/diagramas/` exige fuente `.asta` con su `.png`. La corrección anterior dejó un guion en Markdown (`secuencia-auditoria-torneo.md`) y una lista de cambios para `clases-auditoria.asta`, cuya nota todavía decía que los servicios no usaban el mecanismo.

**Alternativas.** Dibujar los diagramas a mano en Astah o generarlos con su API, como en OD2-151. Para el diagrama de clases, agregar los servicios dentro del diagrama del mecanismo o en uno aparte del mismo `.asta`.

**Decisión y justificación.**
- Se generaron con la API de Astah, igual que OD2-151, para que sean proyectos nativos y editables. Los PNG se exportaron con `astah-command`.
- `secuencia-auditoria-torneo.asta` («Ob2 5 Modificar skills obligatorias con auditoría») muestra `PUT /tournaments/{id}/mandatory-skills`: las validaciones y la captura de códigos anteriores dentro de `Execute`, el `Update` y el `Record` dentro de un `opt [changed]`, y una nota con los rechazos, el rollback y la descripción. Se eligió esta operación porque es la última que se agregó a la auditoría y la única con comparación por conjunto.
- En `clases-auditoria.asta` se conservó el diagrama del mecanismo, y solo se actualizó su nota vencida. Los consumidores (`SkillService`, `TournamentService`, `RoundService`, `AuditDescription` y `TournamentAuditDescription`) van en un segundo diagrama, «Consumidores de la auditoría», exportado a `clases-auditoria-consumidores.png`. Agregarlos al primero lo llenaba de cruces de líneas.
- Se retiró el guion Markdown, porque el `.asta` lo reemplaza. Esta entrada sustituye el párrafo «Diagramas y DoD pendientes» de la entrada anterior.

**Conceptos del curso.** Vista lógica y vista de procesos de 4+1. Transacción como unidad de trabajo. Dependencia de los servicios hacia abstracciones (DIP).

**Evidencia.**
- Los `.asta` se reabrieron con la API y se revisaron.
- Los PNG se revisaron a tamaño real: sin etiquetas tachadas por lifelines ni bordes de fragmentos, y con tildes y flechas legibles.
- Las firmas se contrastaron con el código de la rama: `SetMandatorySkills`, `DescribeMandatorySkills`, `AddChange<T>`, `DescribeChanges`, `StatusChange` y `Generate`.

**Propuesto por IA:** sí. Claude Code generó los diagramas con la API de Astah a pedido de Manuel, durante la review del PR #57. El programa generador no se versiona, porque la fuente es el `.asta`.

**Aceptado/Rechazado:** pendiente de la review de Ciapessoni, responsable de OD2-113. **Cierre:** los diagramas entraron en el PR #57, que Manuel aprobó y mergeó el 8/11. Ciapessoni es el autor de ese PR, así que GitHub no registra una review suya de los diagramas.

## 2026-11-06 — Integración de OD2-102 y presentación de regla ELO (OD2-119, incremento 3A)

**Integración de develop.** Con incrementos 1 y 2 aceptados internamente, se partió de 253bfe9 limpio. Se confirmó el merge del PR #54 en 578703abdfb031bf5821386615adc8b46de8de03 y se actualizó develop por fast-forward. El merge c6c7ff865b0fa14d05fb0bb8ecdb1ff7445dd87a tiene dos padres (253bfe9 y 578703a) y preserva los commits OD2-119. El único conflicto era un agregado al final de esta bitácora: se conservaron literalmente las entradas propias y la entrada OD2-102, sin elegir una en lugar de la otra. Se comprobó backend igual a develop y frontend/evidencias previos intactos antes de iniciar 3A. Los cortes anteriores que describen eloRule ausente conservan su evidencia histórica; este incremento sustituye esa brecha.

**Migración aplicada, separada del frontend.** Release actualizado compiló antes de usar --no-build. Se verificó configuración/destino efectivo .\SQLEXPRESS/FarmeORT, historial de 13 migraciones y detalles de los cuatro QA119. Se aplicó únicamente 20261106161116_AddTournamentEloRule aprobada en OD2-102: FK obligatoria con borrado restringido y regla 1 para los torneos anteriores. El historial quedó en 14; no se recreó la base ni se apuntó a FarmeORT_Dev_JMC. La comparación del GET completo antes/después, excluyendo solo eloRule, preservó todos los datos previos; seguían cinco inscripciones, una ronda y dos batallas antes de los fixtures nuevos. Listado/detalle coincidieron en id/nombre/K. EF no detectó diferencias pendientes de modelo y la API Release quedó en 5193. No se generaron ni editaron migraciones en el trabajo frontend.

**Decisión de presentación y alternativas.** Se comparó duplicar el tipo de regla en cada DTO o reutilizar un modelo compartido. Se eligió EloRule { id, name, kFactor } en shared/models: TournamentSummary lo requiere y TournamentDetail lo hereda. Se descartaron etiquetas/factores fijos, valores de respaldo Estándar/K32 y condiciones truthy, que ocultarían el cero o simularían un contrato ausente. La tabla agrega una columna y el detalle una entrada de generales con los valores reales, bajo la etiqueta Regla ELO del torneo. El ELO actual de jugadores y eloBefore histórico siguen siendo conceptos distintos. No se consulta otro endpoint por torneo, no se agrega administración/selector de reglas y no se modifica el cálculo backend de OD2-102.

**Conceptos del curso.** Contrato tipado compartido y reutilización por herencia de interfaces; separación entre datos administrables del servidor y su presentación; composición sobre la vista existente, sin repetir lógica de negocio; evolución de esquema sobre datos existentes y verificación de compatibilidad, conservando el historial Git mediante merge.

**Verificación y datos reales.** Release de solución aprobado con 12 advertencias existentes, cero errores; 23 pruebas dirigidas de OD2-102 aprobadas (8 cálculo, 7 persistencia, 8 API), sin atribuir una suite completa nueva. Formato .NET verificado, con aviso de carga del workspace. Se agregaron mediante API dos reglas QA119 K cero/K 48 (ids 2/3) y torneos QA119K0/QA119K48 (ids 5/6), sin cambiar destructivamente los anteriores. El segundo registra al jugador de prueba con ELO actual 1216. Las respuestas de la API y el recorrido de la interfaz verificaron K=0/K=48 en listado y ambos detalles como anónimo, Jugador, Organizador y Administrador. Se recargó K=0 y se volvió conservando nombre/estado/desde/hasta. El detalle mostró K=48 separado de ELO actual 1216, sin modificar su historia.

Build Angular productivo aprobado (541,51 kB iniciales), Prettier y whitespace verificados. En viewport emulado 390 × 844, la regla cero es legible y el listado conserva su scroll horizontal local (tabla 807 px, contenedor 351, desplazamiento 456; documento 375). Se guardaron y abrieron capturas del listado y del detalle como Administrador, y del detalle con K cero y el listado en móvil, sin recortar ni reescalar. No se ensayó teléfono físico ni se amplía esa evidencia a todos los dispositivos. Se cerraron sesiones de prueba, se restauró el viewport y la consulta final de logs no registró errores/advertencias.

**Límites, aceptación y uso de IA.** Codex coordinó el merge, verificó la migración autorizada y adaptó modelo/plantillas, con comprobaciones reales de preservación y UI. No se inventa TDD frontend ni se reescribe el historial de OD2-102. La revisión interna de 3A sigue pendiente. **Cierre:** Manuel aprobó el PR #56 el 8/11. La suspensión corresponde a una siguiente subfase frontend contra su contrato: no se implementa aquí ni se transforma OD2-109 en bloqueo formal de OD2-119. Permanecen separados administración de reglas, selector de alta/modificación y acciones de otros tickets. No se declara terminado el ticket completo.

## 2026-11-06 — Lectura compartida de suspensión (OD2-119, incremento 3B)

**Requisito y contrato pendiente.** Se parte de cff217f limpio, con incrementos 1/2/3A aceptados internamente. Jira OD2-109 requiere Suspended y SuspensionReason de dominio (10–200 caracteres), estado/motivo públicos y filtro. Su descripción no fija el nombre JSON de lectura: reason es el parámetro de escritura del PATCH. Se releyeron Jira (Tareas por hacer, sin comentarios), DTO/enum/especificación de develop remoto y búsquedas de rama/PR109, sin encontrar un contrato nuevo de lectura. Se propone suspensionReason por camelCase, opcional y nullable; **no se afirma confirmación del dueño ni un acuerdo previo**. La especificación y enum actuales solo admiten los cuatro estados anteriores; el GET real status=Suspended devuelve 400 Validation. Esto no convierte OD2-109 en bloqueo formal de OD2-119.

**Decisión y alternativas.** Se comparó copiar lógica en listado/detalle, agregar permisos en la lectura o compartir una presentación pequeña. Se eligió TournamentStatusComponent con entradas status/suspensionReason, sin HTTP ni dependencias de sesión. Ambas vistas lo usan y OD2-111 podrá agregar acciones sin duplicar estado/motivo; mantiene el contrato futuro updated → load del contenedor, todavía sin emisores de escritura. Se amplía TournamentStatus de representación, pero TournamentFilterStatus/tournamentFilterStatuses permanecen limitados al servidor actual. Se rechaza también Suspended desde query params antes del GET. Habilitarlo ahora enviaría una consulta inválida; se difiere hasta confirmar e integrar ambos GET y el filtro compatibles.

**Lectura segura y compatible.** Un motivo solo se presenta para Suspended, mediante interpolación de texto; no se interpreta como HTML. Ausente/null/vacío muestra Motivo no informado., sin inventar una causa; fuera de ese estado se oculta un motivo histórico. CSS preserva saltos, corta palabras largas y limita el ancho, manteniendo scroll de tabla. El resto de los DTO, ELO, fechas de calendario, conteos, players Accepted/Eliminated, rounds y navegación no se transforma. Conceptos aplicados: responsabilidad única, composición reutilizable de vistas, compatibilidad de lectura y separación entre capacidad de presentación y contrato de consulta.

**Evidencia frontend, distinta de integración.** Se usó una entrada temporal de QA con banner, fixtures sintéticos y un interceptor que resolvía las solicitudes localmente. Reutilizó las rutas, componentes e interceptores de la aplicación en un build separado. La sesión de Jugador simulada permitió revisar la presentación. Se revisaron seis casos en listado/detalle como anónimo y Jugador simulado: motivo normal, largo de 200 caracteres con salto/palabra larga/etiqueta literal, ausente, null, respuesta actual sin campos nuevos y motivo de InProgress oculto. Cero img/script creados; Accepted y ELO1216 separados del Eliminated; K=0 y fechas intactos. Viewport emulado 390×844: documento375, detalle351, motivo de tabla192 con scroll local, sin overflow global. Siete JPEG guardados y abiertos, incluida la tabla móvil reemplazada después de detectar una primera captura defectuosa. El servidor aislado y sus pestañas se cerraron; viewport restaurado.

**Regresión real y calidad.** GET reales en FarmeORT y UI normal5193/4200: cinco torneos públicos, listado name=Detalle/status=InProgress → detalle QA119DETALLE → regreso con filtros, fechas2030-03-01..05, tres Accepted con ELO1216/1200/1200 y regla EstándarK32. Sin motivo nuevo ni contenido inventado. Sin cambios de datos, migraciones ni suites backend. Build Angular productivo (541,51kB iniciales), build aislado, Prettier y whitespace aprobados. Consola real sin errores/advertencias; el registro del arnés conserva el error de chrome-error:// previo a Angular por el primer servidor de prueba inaccesible, separado del resultado de aplicación. No se atribuye integración real de suspensión a los fixtures ni se inventa TDD frontend.

**Uso de IA y aceptación.** Codex propuso y ejecutó la separación entre estados representables/filtros y el componente compartido; se aceptó para evitar duplicación y consultas que el servidor rechaza. Se descartó activar mocks mediante un flag de la aplicación normal: la entrada de QA se compiló por separado, resolvió el tráfico localmente y su servidor quedó detenido. No se implementan transiciones, autorizaciones ni acciones OD2-111. Pendientes: confirmación de suspensionReason, integración y verificación real del nuevo contrato/filtro, y revisión interna de3B. La aceptación interna anterior no es review formal del PR ni cierre del ticket.

## 2026-11-06 — Cierre documental y preparación de revisión de OD2-119

Los incrementos1/2/3A/3B fueron aceptados internamente por el coordinador, con implementación revisada b7d6ea5. Este corte actualiza el estado vigente sin borrar la evidencia histórica de pruebas, decisiones y revisiones entonces pendientes. La review formal de Manuel y Rodríguez, los checks del futuro PR y el cierre del ticket siguen pendientes; no se presentan como completados.

Se contrastaron Jira OD2-119 (En curso), su DoD, PLANS §10 y la plantilla real. Se eligió una matriz breve en README para separar requisitos verificados contra API real, presentación de suspensión con fixtures y contrato/integración pendientes, en lugar de marcar indiscriminadamente todo el DoD. suspensionReason permanece propuesto; filtro e integración reales de Suspended no se ejecutaron. La ausencia de109 no es bloqueo formal para presentar119. Acciones y componentes consumidores permanecen fuera de alcance; se conserva el contrato de composición documentado.

Fetch confirmó origin/develop578703a sin avances nuevos. Es ancestro de la rama: el diff de PR solo contiene frontend/QA/documentación/evidencia de119, sin backend ni migraciones de102 repetidos como propios. Planificación privada excluida; main/configuración/tsconfig normales no importan QA y el dist productivo vigente no contiene sus marcadores. Se comprobaron enlaces locales y capturas representativas ya guardadas. Se reutilizó evidencia vigente, sin builds/suites/recorridos nuevos ni cambios de datos. Codex asistió en contraste de fuentes, matriz y borrador de PR; se aceptó la distinción entre aceptación interna y formal y se rechazó declarar integración de suspensión desde fixtures. Este cierre no publica PR, mensajes ni cambios Jira.

## 2026-11-07 — Limpieza de QA para la revisión de OD2-119 (PR #56)

Para concentrar el diff en la funcionalidad y su documentación, se retiraron el arnés temporal y los archivos de evidencia. El README resume el contrato vigente y distingue las verificaciones previas con API real de la presentación de suspensión con fixtures. Se reservaron dos capturas para adjuntar al PR.

**Uso de IA.** Codex ejecutó el recorte solicitado por JMC y verificó que los cambios se limitaran a documentación, arnés y evidencia. Las decisiones de diseño y el alcance de las comprobaciones previas se conservan en esta bitácora.

## 2026-11-07 — Puntos de integración del detalle de torneos (OD2-119, PR #56)

**Problema.** Varias pantallas se enchufan en el detalle del torneo:
- OD2-123: inscribirse y cancelar la inscripción;
- OD2-122: skills obligatorias;
- OD2-127: generar ronda y finalizar;
- OD2-111: suspender, reanudar y cancelar;
- OD2-129: cuadro gráfico.

Si cada ticket decide por su cuenta dónde se monta y cómo pide que se recargue el detalle, tres PRs editan la misma plantilla a la vez.

**Alternativas.**
1. Que cada ticket agregue su bloque cuando llegue.
2. Dejar ahora los lugares por rol y fijar un contrato de recarga.
3. Que cada hijo vuelva a pedir el torneo por su cuenta.

**Decisión y justificación.** Se eligió la 2.
- Debajo de `<app-tournament-overview>` hay una `<section aria-label="Acciones del torneo">` con un `@if` por rol: Jugador, Organizador dueño (`user.id === detail.organizerId`) y Administrador. Hoy está vacía.
- El cuadro va afuera de esos `@if`, porque también lo ve el anónimo, y usa `detail.rounds`.
- Los hijos reciben el detalle y, tras una acción exitosa, emiten `updated`. El padre lo conecta con `(updated)="load()"`, así hay una sola carga del detalle y un solo dueño.
- **`load()` no vacía el detalle al recargar.** El spinner solo aparece en la primera carga (`loading() && !tournament()`). Si `load()` hiciera `tournament.set(null)`, la sección de acciones se destruiría en cada recarga, y el hijo que emitió `updated` perdería su estado (por ejemplo, el mensaje de éxito) y la pantalla parpadearía. Un error de la recarga sí reemplaza el detalle por el aviso y el botón de reintento.

**Conceptos del curso.** Composición de componentes con entradas y salidas (`input`/`output`). Responsabilidad única: el padre carga y los hijos actúan. Estado con signals.

**Evidencia.** Recorrido contra la API real con una base descartable:
- el listado muestra los filtros aplicados con fechas `dd/MM/yyyy` y la skill por nombre;
- el detalle muestra la regla, las obligatorias y los jugadores aceptados;
- llamar a `load()` con el detalle cargado mantiene montados `app-tournament-overview` y la sección de acciones durante la recarga;
- la consola queda sin errores y `ng build` pasa.

**Limpieza de la review.**
- La validación de ids enteros positivos de 32 bits quedó en `shared/utils/positive-id.ts`, compartida por el detalle y el filtro de skill.
- Reintentar las skills ya no borra la alerta de un fallo de torneos.
- Se quitaron del README los párrafos de verificación, que quedan en esta bitácora.

**Uso de IA.** Codex preparó los puntos de inserción a pedido de JMC. En la review del PR #56, Claude Code corrigió la recarga del detalle y la limpieza a pedido de Manuel. El equipo revisa el resultado en el PR.

### 2026-11-09 — Consulta HTTP de auditoría (OD2-114)

**Problema.** La consulta recibe límites de reloj local mientras que el historial se guarda en UTC. El binding genérico de ASP.NET acepta variantes de fecha y mayúsculas que quedan fuera del contrato de la consulta.

**Decisión.** El DTO valida el nombre exacto de entidad y parsea fechas locales con formatos explícitos y cultura invariante. El servicio interpreta los límites en la zona de `TimeProvider`, rechaza horas ambiguas o inexistentes y busca el intervalo UTC semiabierto. El repositorio filtra y ordena en la base por fecha descendente e ID ascendente. El DTO de salida usa `DateTimeOffset` para representar el desplazamiento de cada evento y conserva el nickname histórico. Los filtros de autenticación y autorización habilitan la lectura solo al Administrador y el filtro global mantiene el cuerpo uniforme de errores.

**Evidencia.** TDD de autenticación, rol, representación y formato exacto de la query. La integración HTTP verifica dos offsets a ambos lados de un cambio de hora y Newman ejecutó 35 solicitudes con 78 aserciones aprobadas en SQL Server aislado. El contrato queda en [especificación §3.18](especificacion-api.md#318-consulta-de-auditoría-od2-114).

**Uso de IA y aceptación.** Codex redactó el contrato e implementó y verificó los tres incrementos. JMC confirmó aplicar el ID obligatorio de Jira mientras se obtiene la aclaración docente. La integración queda pendiente de revisión local. **Cierre:** Manuel aprobó el PR #59 el 9/11.

## 2026-11-09 — Pantalla de consulta de auditoría (OD2-115)

**Decisión.** El menú y el guard reutilizan el rol Administrador. La pantalla envía los valores de `datetime-local` como texto ISO local para que la API los interprete en la zona del servidor. En la tabla se formatean la fecha, la hora y el offset de cada registro a partir del texto recibido, preservando su orden y precisión. La alerta global muestra el motivo y los detalles de los rechazos.

**Evidencia y uso de IA.** Codex implementó la pantalla en dos cortes y la verificó contra una copia separada del backend OD2-114 (`64c0f77`) con SQL Server de prueba. Se comprobó el acceso por rol, el listado con tres registros, el resultado vacío, la validación local y el rechazo de una hora local inexistente. El build de Angular aprobó y la integración queda pendiente de revisión local. **Cierre:** Manuel aprobó el PR #60 el 9/11.

## 2026-11-09 — Importadores JSON y XML: un assembly por formato, copia a Plugins/ sin referencia y lectura defensiva (OD2-106)

**Problema:** la letra pide entregar compilados al menos dos importadores, uno JSON y otro XML, cada uno en su assembly y cargados por reflection desde `Plugins/` (OD2-104). Quedaban tres decisiones. La primera, cómo llegan las dll a `Plugins/` en el build y en el publish sin que la WebApi las referencie y sin copiar el contrato. La segunda, qué forma tienen los archivos. La tercera, qué hace el importador con lo que el archivo no trae bien, si las reglas de 2.2 viven solo en el alta (OD2-105).

**Alternativas:**
- Copia a `Plugins/`: (a) un `ProjectReference` de la WebApi a cada importador con `ReferenceOutputAssembly="false"`; (b) que cada importador copie su dll al terminar su propio build y que el publish de la WebApi copie lo que haya en su `Plugins/`; (c) copiarlas a mano antes de cada demo.
- Lectura del JSON: (a) deserializar directo a `ImportedSkill`; (b) recorrer un `JsonDocument`.
- Apertura del XML: (a) `XDocument.Load(ruta)`; (b) `File.OpenRead` y un `XmlReader` sin DTD.
- Tests: (a) un proyecto para los dos importadores; (b) uno por importador.

**Decisión y justificación:**
- **Copia, (b).** Con (a) la WebApi no compila contra los tipos, pero el `.csproj` los nombra y ordena el build: "la WebApi no los referencia" deja de ser literal, que es justo lo que se defiende. El target `CopyToWebApiPlugins` de cada importador copia solo `$(TargetPath)`. Con `<Private>false</Private>` el contrato ni siquiera está en la salida del importador. El target `PublishPlugins` de la WebApi no nombra importadores: copia `$(OutDir)Plugins\*.dll` al publish y avisa si está vacío. El costo es que el publish depende de haber compilado la solución en la misma configuración; queda en `Datos/README.md`. (c) se olvida el día de la defensa.
- **JSON, (b).** Deserializar a `string?` falla con `"difficulty": 3`, que es como se escribe naturalmente, y todo el archivo quedaría como mal formado. Con `JsonDocument`:
  - un texto da su valor y un número, su texto original;
  - lo demás da `null`, porque con el texto crudo `["a","b"]` pasaría como un nombre válido de 9 caracteres;
  - los nombres de campo no distinguen mayúsculas;
  - un elemento que no es un objeto llega como una skill sin datos y se rechaza en su posición, porque la importación no es todo o nada.
- **XML, (b).** Los dos tests rojos lo mostraron. `XDocument.Load(string)` toma la ruta como URI y la descarga por HTTP: el test dio `HttpRequestException`. `XDocument.Load(Stream)` procesa DTD, y una entidad externa (XXE) metería un archivo del servidor en la descripción de una skill del catálogo público. Ahora se abre con `File.OpenRead` y `DtdProcessing.Prohibit`. Leer el stream con `XmlReader` respeta la codificación declarada, cosa que `File.ReadAllText` no hace. Los nombres de los elementos distinguen mayúsculas, como en todo XML.
- **Fuente ilegible.** Cada uno de estos casos se traduce a `SkillImportSourceException`, con un mensaje propio que no lleva la ruta ni el detalle del parser (bitácora del 2026-11-06):
  - `IOException`, que incluye la carpeta inexistente;
  - `UnauthorizedAccessException`, que en Windows es lo que da una ruta a una carpeta sin barra final;
  - `ArgumentException`, que da una ruta con un carácter inválido como `\0`: pasa la validación de argumento obligatorio y sin esto respondía 500;
  - `JsonException` o `XmlException`;
  - la raíz equivocada.
  Lo que falta en una skill no es un error del importador: llega en `null` y lo rechaza el alta de 2.2 con su motivo.
- **Código repetido entre los dos importadores.** Son unas diez líneas de apertura del archivo. No se movieron a `Abstractions`: eso cambiaría el contrato de terceros por comodidad propia, y cada plugin se versiona y despliega solo.
- **Nombres `JSON` y `XML`, sin espacios**, porque van en la URL y en la auditoría. El parámetro es `path`, de texto y obligatorio (supuesto del foro, punto 3).
- **Tests, (b).** Hay un proyecto de test por assembly productivo, como en el resto de la solución. Referencian el contrato directamente, porque el `Private=false` del importador no lo copia.

**Conceptos del curso:** OCP (un formato nuevo es una dll nueva, sin tocar la aplicación ni el front); DIP (los importadores dependen solo del contrato); plugins por reflection; independencia de librerías; CCP y CRP (cada importador cambia y se reusa por su lado, así que no comparten código); validación en la frontera de confianza (XXE, descarga por URL).

**Evidencia:** rama `feature/OD2-106-importadores`.
- **Ciclos rojo/verde:**
  - `JsonSkillImporterTests`: 14 tests, 11 ciclos;
  - `XmlSkillImporterTests`: 12 tests, 8 ciclos, entre ellos la URL y la DTD.
- **Tests de cobertura:** campos faltantes, carpeta inexistente, BOM con tildes y codificación declarada.
- **Suite completa:** 1271 tests, 0 fallos. 100 % de líneas y ramas en `JsonSkillImporter` y `XmlSkillImporter`.
- **Build y publish:** el publish de la WebApi a una carpeta temporal deja `Plugins/` con las dos dll y `FarmeORT.SkillImporters.Abstractions.dll` solo en la raíz, con y sin `-r win-x64`.
- **Contra la API publicada** (SQL Server LocalDB, base con datos descartable):
  - sin dll, `GET /skill-importers` da `[]`;
  - al copiarlas con la API corriendo aparecen `JSON` y `XML`;
  - cada archivo de `Datos/importacion/` importa 4 skills y rechaza 9 con su motivo;
  - la segunda vez se rechazan todas por duplicadas;
  - una ruta inexistente o el archivo JSON en el importador `XML` responden 400;
  - `AuditLogs` registra "Se importó la skill 'XML04' con el importador 'XML'.";
  - las tildes se guardan bien;
  - una dll cargada se borra con la API corriendo.
- **Postman:** la carpeta `skill-importers` con `importSourcePath` apuntando al ejemplo JSON corre 12 requests y 30 aserciones, sin fallas. Cierra el camino feliz con importadores reales que OD2-105 dejó para este ticket.
- **Sin migración ni diagrama nuevo:** el modelo no cambió y la secuencia de importación es la de OD2-105.

**Propuesto por IA:** sí. Claude Code implementó el ticket y propuso:
- la copia a `Plugins/` sin referencia;
- la lectura del JSON con `JsonDocument`;
- abrir el XML como archivo y sin DTD;
- un proyecto de tests por importador.

Una segunda revisión con otro modelo señaló tres cosas, y las tres se aceptaron:
- la trampa de la dificultad numérica;
- la descarga por URL de `XDocument.Load`;
- la referencia directa al contrato en los tests.

En la review del PR #61, Codex señaló que una ruta con un carácter nulo terminaba en 500. Se aceptó y se corrigió con un ciclo rojo/verde en cada importador.

En la review del PR #61, Ciapessoni señaló que con la receta de entrega (`-r win-x64`) el `OutDir` agrega `win-x64` y el publish no encontraba los plugins, que el build deja un nivel arriba. Se reprodujo (el publish salía sin `Plugins/`) y el target `PublishPlugins` pasó a leer la carpeta fija donde los copian los importadores, sin el RID. La API publicada con esa receta lista `JSON` y `XML`.

## 2026-11-10 — La fecha de inicio no anterior a hoy es una regla del alta (OD2-97, PR #65)

**Problema:** `Tournament.SetDates` rechazaba un inicio anterior a hoy también al modificar. Un torneo Abierto cuya fecha de inicio ya había pasado no se podía editar, ni siquiera para cambiar el nombre conservando la fecha. Figuraba en "Errores conocidos" del README.

**Alternativas:**
- Mantener la regla en `SetDates` y compararla contra la fecha guardada al modificar.
- Sacarla de `SetDates` a un método del dominio (`EnsureStartDateIsNotPast`) que solo invoca `TournamentService.Create`.

**Decisión y justificación:** la segunda. La letra (Ob1, 2.3) dice "la de inicio no anterior a la fecha actual al momento del alta", así que la modificación solo exige fin posterior al inicio. La regla sigue en el dominio y el servicio decide cuándo aplica. El formulario Angular ya la aplicaba solo al crear.

**Conceptos del curso:** invariantes del dominio frente a reglas de un caso de uso, TDD para reproducir un error antes de corregirlo.

**Evidencia:**
- Integración `UpdateOpenTournamentWithPastStartDateIsAccepted` (rojo/verde).
- `CreateWithPastStartDateThrows` en `TournamentServiceTests`: cubre que el alta siga rechazando la fecha pasada; falla si se quita la llamada de `Create`.
- Postman: dos PUT válidos con fecha de inicio pasada en `tournaments/Modificacion (PUT)`; el POST "Invalido - inicio en el pasado" sigue respondiendo 400.

**Propuesto por IA:** el test de servicio y esta entrada los agregó Claude Code en la review del PR #65; la corrección es de Rodríguez.

**Aceptado/Rechazado:** aceptado por Manuel en la review del PR #65.

## 2026-11-09 — Listado y búsqueda de usuarios (OD2-124, incremento 1)

**Problema.** El Administrador necesita consultar y buscar usuarios sin permitir el acceso a otros roles. Las búsquedas sucesivas pueden responder fuera de orden. La integración con Torneos también necesita consultar usuarios sin filtros para su selector de organizadores.

**Alternativas.** La entrada original contrapuso mantener las búsquedas simultáneas activas, haciendo depender el resultado del orden de llegada, con cancelar la suscripción anterior mediante `switchMap`. Al integrar Torneos se resolvió la coexistencia de servicios de usuarios conservando un único `UserService`. Esta actualización explica también la diferencia entre proteger solo la entrada al padre con `canActivate` y volver a comprobar cada pantalla hija con `canActivateChild`; no se presenta esa explicación de la review como un debate registrado durante la implementación inicial.

**Decisión y justificación.** El listado reutiliza el guard de Administrador, los interceptores y la alerta compartida. El servicio envía los filtros no vacíos sin recortar espacios y deja la coincidencia parcial y la combinación de filtros en la API según [§3.4](especificacion-api.md#34-usuarios-administración). `switchMap` permite que solo la búsqueda más reciente actualice el listado. El servicio único conserva los métodos de mantenimiento, los filtros y `getAll()` sin argumentos; Torneos usa esta última forma y selecciona los usuarios con rol Organizador. Se mantienen ambos guards: `canActivateChild` comprueba sesión y rol también al navegar entre pantallas hijas, cuando el padre puede seguir activo. A pedido de Manuel se agrega una columna de solo lectura con `user.elo`, para observar que un cambio de rol conserva el valor recibido de la API.

**Conceptos del curso.** Separación de presentación y acceso HTTP, reutilización de servicios mediante inyección de dependencias, programación reactiva y control de acceso. El guard mejora la navegación; la autorización efectiva sigue en la API.

**Evidencia histórica y límites.** Codex implementó los cortes `7eb20c6` y `912a7c2` y verificó en Edge los accesos, la búsqueda con datos de SQL Server aislados, el resultado vacío, la limpieza, las respuestas fuera de orden y un 403 real. La API de esa ejecución era `431c1c1`; el 403 devolvió `details: []`. Esa evidencia anterior no acredita el recorrido posterior a las integraciones con develop.

**Revisión del 11/11/2026.** Tras incorporar `origin/develop` en `dcd6274`, se observaron en Opera el acceso desde el menú como Administrador, el listado con ELO y acciones, una búsqueda combinada con mayúsculas mezcladas y el bloqueo sin sesión de `/users`, `/users/new` y `/users/2/edit`. El recorrido utilizó el frontend corregido y la API Release de `17bc788`, con SQL Server Express aislado. Ciapessoni completó manualmente el recorrido visual y la captura del PR.

**Uso de IA y estado.** Codex asistió en implementación, verificación e integración, y aplicó las observaciones de la review de Manuel. Implementado en el [PR #63](https://github.com/IngSoft-DA2/255503-302873-308985/pull/63).

## 2026-11-09 — Alta, edición y baja de usuarios (OD2-124, incremento 2)

**Problema.** El mantenimiento administrativo debe crear, editar y eliminar usuarios, conservar la contraseña cuando no se pide cambiarla y mantener el ELO al cambiar el rol. Comparte reglas de datos personales con el registro público, pero agrega decisiones y restricciones propias del Administrador.

**Alternativas.** La implementación registrada extrajo las validaciones del registro y reutilizó un formulario para alta y edición administrativa; la entrada original no dejó un inventario de otras alternativas evaluadas. Para explicar esa decisión en esta review se comparan ahora duplicar las reglas, compartir las funciones de validación o unificar también las plantillas en un componente general. Esta comparación es actual, no evidencia de una discusión histórica. También se explica ahora la prevención local de acciones sobre la propia cuenta frente a permitir la solicitud y mostrar después el rechazo del servidor.

**Decisión y justificación.** Se mantienen las validaciones compartidas para evitar que registro y administración difieran en nombre, nickname, contraseña o edad. El formulario administrativo conserva su propia plantilla porque incorpora rol, contraseña opcional en edición y restricciones de administración; unificarla con registro exigiría condicionar comportamientos distintos. El dominio usa `char.IsLetterOrDigit` por unidad UTF-16 y rechaza pares sustitutos; el patrón del nickname reproduce esa restricción y ahora lo explica. Se retira `Object.hasOwn(roleNames, role)`: el rol sigue siendo obligatorio, el select ofrece los roles admitidos y la API mantiene su validación y contrato.

El nacimiento viaja como fecha de calendario. La contraseña empieza vacía en edición: omitirla en el PUT conserva el hash actual y completarla envía el texto sin recortar. El ELO solo se muestra en el listado; no se incorpora al formulario ni a sus requests. La UI oculta las acciones sobre la cuenta propia y bloquea la edición directa y el envío antes de solicitar una modificación o una baja. Por eso esos rechazos no se muestran como alertas HTTP en el flujo normal: la API conserva `SelfModification` y `SelfDeletion` para solicitudes directas. El backend decide si un compromiso vigente impide cambiar el rol o eliminar. Una baja exige confirmación y, si termina bien, recarga con los últimos filtros aplicados.

**Conceptos del curso.** Reutilización y cohesión de reglas compartidas, separación de responsabilidades entre formularios, dominio como fuente de verdad y validación en cliente y servidor. La prevención en la UI no sustituye las reglas de negocio ni la autorización de la API.

**Evidencia histórica y límites.** Codex implementó `7d3ff2b` y `96a3a53` y verificó ambos cortes en Edge contra la API de `431c1c1`, con SQL Server aislado. Se comprobó alta, edición sin nueva contraseña y con cambio de contraseña, cambio de rol con ELO conservado, ambos rechazos de cambio de rol por compromisos activos, confirmación de baja y rechazos por torneo, inscripción y batalla. Los rechazos reales probados tenían `details: []`; no prueban un rechazo con detalles no vacíos. Esa ejecución y su captura anteceden a los merges con develop.

**Revisión del 11/11/2026.** Con frontend y API Release de `17bc788`, en la base exclusiva `FarmeORT_QA124Review_20261111`, se observó el alta desde la UI y el cambio Jugador → Organizador sin nueva contraseña. El listado mostró ELO 1379 antes y después; ese valor se había fijado solo en SQL de QA para distinguirlo del inicial 1200. Un correo duplicado mostró «El email ya está en uso.» y conservó el borrador. La fila de la cuenta propia apareció sin acciones. Las solicitudes HTTP directas de modificación y baja propia devolvieron 409 `SelfModification` y `SelfDeletion`, ambas con `details: []`. Ciapessoni completó manualmente la baja con confirmación y el resto del recorrido visual.

**Uso de IA y estado.** Codex asistió en los dos incrementos y en las correcciones de review. Se aceptan los ajustes pedidos por Manuel y se conserva la plantilla administrativa por sus diferencias funcionales. Implementado en el [PR #63](https://github.com/IngSoft-DA2/255503-302873-308985/pull/63). Claude Code, en la review de Manuel, resolvió el conflicto con `develop` y quitó de estas dos entradas las referencias a pendientes que el merge dejaba desactualizadas.

## 2026-11-10 — Pantallas de reglas de ELO y selector de regla en torneos (OD2-103)

**Problema.** El Administrador tiene que poder crear y modificar reglas de ELO, y el alta y la modificación de torneos tienen que elegir una regla. La decisión de fondo (sin regla por defecto, `eloRuleId` obligatorio) es de OD2-102 y está en la especificación (3.6 y 3.15).

**Decisión.**
- **Listado y formulario separados** (`/elo-rules`, `/elo-rules/new`, `/elo-rules/:id/edit`), como skills y torneos, con `roleGuard('Administrator')` en las rutas y el menú visible solo para el Administrador.
- **Selector de regla obligatorio y sin preselección en el alta**, para que el administrador la elija a conciencia en vez de heredar una por omisión. En la modificación se preselecciona la regla actual del torneo.
- **Rechazos por el interceptor.** Los 400 (rangos) y 409 (nombre duplicado) los muestra la alerta global con `message` y `details`; los componentes no atrapan errores. Cada carga limpia el rechazo anterior, para que un reintento exitoso no deje visible el error viejo.
- **El formulario valida lo mismo que la API:** nombre de 3 a 30 caracteres y K entero de 0 a 64. Como `min` y `max` aceptan decimales, se bloquea el envío si K no es entero.

**Propuesto por IA.** Claude Code implementó las pantallas. En la review del PR #64, el bot de Codex señaló que una respuesta tardía del guardado redirigía después de salir del formulario (se aceptó: `takeUntilDestroyed`). Rodríguez, con ayuda de opencode, señaló la falta de esta entrada, el rechazo que quedaba visible tras reintentar, un "Reintentar" en el formulario y el `aria-label` de los links "Editar"; se aceptaron. Se descartó leer el id con `paramMap` en vez del snapshot: ninguna pantalla navega de una regla a otra sin pasar por el listado.

## 2026-11-11 — Pantallas de batallas: consulta, lanzar skill y fallo (OD2-128)

**Problema.** El front tiene que cubrir 1.7 (listado con torneo obligatorio y detalle), 1.8 `*` (el Jugador lanza skills) y 1.9 `*` (el Organizador falla la batalla), mostrando los rechazos de la API con su motivo. El contrato es el de la especificación 3.11 a 3.13.

**Decisión.**
- **Listado y detalle en `/battles`**, con los filtros en la URL como en torneos. El listado pide también `GET /tournaments/{id}` para ofrecer las rondas y los jugadores del torneo como opciones de filtro; al Organizador solo se le ofrecen sus torneos. El alcance por rol lo decide la API (403 si no corresponde).
- **Las acciones son hijos del detalle** (`app-battle-cast`, `app-battle-verdict`) con el patrón de `TournamentCancelComponent`: reciben la batalla y, tras una acción exitosa, emiten un texto con el resultado (turno registrado, nuevo estado y a quién le toca; o el nuevo ELO de ambos) que el padre muestra mientras recarga el detalle. Así el resultado sigue visible aunque la acción deje de aplicar (8.º turno → En arbitraje; batalla fallada).
- **El selector de skills reproduce `Battle.Cast`:** repertorio propio menos las ya lanzadas por el jugador y, si le quedan tantas obligatorias pendientes como turnos propios, solo obligatorias. La API sigue siendo la fuente de verdad.
- **El formulario de lanzamiento se muestra a todo Jugador mientras la batalla está Pendiente**, también cuando no es su turno, para que el rechazo `NotYourTurn` se vea con su motivo (requisito de 1.8). El de fallo se muestra al Organizador, que solo llega al detalle si organiza el torneo (si no, 403 `NotTournamentOrganizer`).
- **El comentario del fallo se valida en el cliente con 10 a 500 caracteres sin espacios extremos**, igual que `Battle.Resolve`, y el fallo pide confirmación. Una batalla Pendiente se falla como abandono.
- **Repertorio de OD2-125.** Lanzar skill usa `PlayerSkillService` de OD2-125. Mientras ese PR no estaba mergeado se copió idéntico, y al integrar `develop` git unió ambas copias sin conflicto.

**Límites.** El rechazo por torneo Suspendido todavía no existe en el backend (OD2-109/110): el detalle avisa si el torneo está Suspendido y el interceptor mostrará el rechazo cuando la API lo devuelva. Las skills repetidas o no declaradas no se ofrecen en el selector, así que esos rechazos solo aparecen si el estado cambió entre la carga y el envío.

**Conceptos del curso.** Componentes contenedor y presentacional (detalle y acciones), comunicación padre-hijo con `input`/`output`, estado con signals y `computed`, validación en cliente sin reemplazar la del servidor, y un único punto de manejo de errores (interceptor).

**Evidencia.** Verificado contra la API local de `develop` con un torneo sembrado de 4 jugadores: rechazo `NotYourTurn` visible; con 6 turnos sin la obligatoria, el selector del 7.º solo ofreció la obligatoria; 8.º turno → En arbitraje; fallo con comentario corto bloqueado en el cliente; fallo válido con ELO 1200 → 1216 / 1184; abandono de una batalla Pendiente; listado del Administrador sin acciones.

**Propuesto por IA.** Claude Code implementó las pantallas y esta entrada.

## 2026-11-11 — Consulta del repertorio del jugador (OD2-125, incremento 1)

**Problema.** El repertorio devuelve `skillId`, nivel y fecha, pero la pantalla necesita código y nombre sin perder declaraciones de skills desactivadas ni confundir una consulta fallida con un repertorio vacío.

**Alternativas.** Se consideraron una consulta completa del catálogo o una por declaración; se eligió la primera para evitar una solicitud por fila. También se comparó convertir la fecha a `Date` con formatear sus partes de calendario.

**Decisión y justificación.** `/my-skills` es lazy y usa `roleGuard('Player')`. El servicio de repertorio reutiliza environment e interceptores; `forkJoin` reúne declaraciones y catálogo completo, incluidas inactivas. Se relacionan por ID sin descartar declaraciones; si falta el catálogo se conserva el ID, nivel y fecha. La fecha se muestra como `DD/MM/AAAA` sin conversión horaria. Carga, vacío y error son estados distintos; cualquier consulta fallida permite reintentar y utiliza la alerta compartida.

**Conceptos.** Separación de responsabilidades, servicios inyectados, composición de observables y autorización por rol.

**Evidencia.** Verificado contra la API real: acceso solo para Jugadores, repertorio vacío y con varias declaraciones, una skill desactivada que sigue visible y recuperación con Reintentar tras un error.

**Uso de IA.** Codex asistió en implementación, contraste del contrato y verificación. Se adoptaron la consulta conjunta y el formato de calendario por los motivos anteriores. Implementado en el [PR #66](https://github.com/IngSoft-DA2/255503-302873-308985/pull/66).

## 2026-11-11 — Declarar y quitar skills del repertorio (OD2-125, incremento 2)

**Problema.** Las opciones pueden quedar obsoletas entre la carga y el envío. Quitar requiere confirmación junto a la acción y una decisión del servidor sobre compromisos vigentes.

**Alternativas.** Se comparó volver a consultar el catálogo por cada alta con reutilizarlo y permitir actualizarlo; se eligió reutilizarlo porque una consulta adicional tampoco elimina cambios concurrentes. Tras el POST se incorpora la respuesta confirmada, sin anticipar el éxito. Para la baja se consideraron el diálogo nativo y la confirmación en pantalla; se eligió esta última y, en la review de Manuel, se trasladó a la fila para conservar el contexto en repertorios largos.

**Decisión y justificación.** El selector ofrece activas no declaradas, sin imponer mínimo ni máximo de cantidad. Esto previene duplicados locales, así que el 409 `PlayerSkillAlreadyDeclared` solo aparece si otra sesión declara después de cargar (lo mismo pasa con `InactiveSkill` si se desactiva la skill). Ante un 409 la alerta muestra el motivo y la pantalla recarga repertorio y catálogo, para que la skill rechazada salga del selector y la declaración hecha desde la otra sesión aparezca. El nivel debe ser entero 1–5. La fecha del input de calendario debe estar completa y no superar hoy; se envía `yyyy-MM-dd` sin convertirla a un instante. A pedido de Manuel se retiró la validación manual del calendario (expresión regular, bisiestos y días por mes): el navegador ya entrega `''` o una fecha válida y la API mantiene la validación definitiva. Solo queda `today()`, que arma la fecha local como `yyyy-MM-dd` para el `max` del input y la comparación.

La confirmación identifica código y nombre, o ID si falta el catálogo, junto a la fila. Cancelar no envía DELETE; confirmar bloquea operaciones incompatibles y solicitudes repetidas. Todas las declaraciones, incluidas las inactivas, se pueden intentar quitar. El servidor decide si están comprometidas; un rechazo conserva la fila y presenta `message` y `details`. Se mantiene la recarga después del DELETE para recuperar el repertorio y la disponibilidad vigentes del catálogo, aunque implique dos GET.

**Conceptos.** Validación de presentación y dominio, estado reactivo derivado, reutilización y servidor como autoridad ante concurrencia y compromisos.

**Evidencia.** Verificado contra la API real: alta y consulta, validaciones locales, duplicado entre sesiones, desactivación concurrente, cancelación sin DELETE, baja libre, rechazo por una inscripción Accepted con la skill obligatoria en un torneo Abierto y baja de una skill inactiva. El rechazo con el torneo Suspendido queda pendiente de OD2-109.

**Uso de IA.** Codex asistió en diseño, implementación y verificación. Se adoptaron las simplificaciones y la confirmación junto a la fila solicitadas por Manuel; se conserva la estrategia de recarga. En la review de Manuel, Claude Code agregó la recarga tras un 409, devolvió a su lugar la entrada de OD2-97 que había movido el merge con `develop` y recortó estas entradas. Implementado en el [PR #66](https://github.com/IngSoft-DA2/255503-302873-308985/pull/66).

## 2026-11-12 — Generar rondas desde el detalle del torneo (OD2-127, incremento 1)

**Problema.** El Organizador dueño necesita generar rondas, confirmar la acción y consultar las batallas creadas, sin reproducir las reglas de negocio en el cliente.

**Alternativas e historia.** El incremento inicial usó confirmación en pantalla y conservó la respuesta del POST en el padre para mostrarla si fallaba el GET posterior. En la review del PR #71 del 13/11/2026, Manuel pidió seguir el patrón de Cancelar: confirmación nativa, notificación sin resultado y recarga del detalle. Se adoptó esa simplificación y se retiraron el resultado separado, la coordinación de acciones y sus mensajes.

**Decisión y justificación vigente.** El hijo visible solo para el Organizador dueño en Abierto o En curso confirma y ejecuta `POST /tournaments/{id}/rounds`, sin datos de entrada. Conserva su indicador de petición en curso, recibe la carga del padre y libera la suscripción al destruirse. Al tener éxito emite `updated` sin transportar el resultado; el padre ejecuta `load()`. La última ronda se muestra desde `detail.rounds.at(-1)`, con batallas, participantes, ELO previo, comienzo indicado por `playsFirst` y enlaces de batalla. No se calculan emparejamientos. Los slots ajenos, filtros y cancelación de consultas anteriores se conservan.

La API decide cupo y batallas sin resolver; los rechazos pasan por la alerta compartida. Si falla el GET posterior, se usa el error habitual del detalle: Reintentar solo consulta, sin repetir POST ni interpretar un 409 como éxito.

**Conceptos del curso.** Componentes contenedor y presentacional, input/output, reutilización y servidor como autoridad de reglas y resultados.

**Evidencia.** Se conserva la verificación histórica del incremento inicial en PROGRESO. La corrección de review pasó build productivo, Prettier y revisión del diff. La API real confirmó correspondencia entre rondas y GET y rechazos esperados. Juan completó después el recorrido de interfaz (desistimiento, envío único, rechazos y recuperación del GET) y actualizó las capturas del PR #71. Manuel revisó y aprobó el PR el 13/11/2026.

**Propuesto por IA.** Codex implementó inicialmente la confirmación en pantalla y el estado separado; esas decisiones se descartaron en la review de Manuel. Codex aplicó la confirmación nativa y la lectura desde GET solicitadas, reduciendo estados y manteniendo las reglas en el servidor.

## 2026-11-12 — Finalización y campeón confirmado por la API (OD2-127, incremento 2)

**Problema.** El Organizador dueño debe finalizar el torneo y cualquier visitante debe poder consultar el campeón al volver a abrirlo.

**Alternativas e historia.** El incremento inicial tipó la respuesta del PATCH y conservó el campeón en el padre, porque entonces el GET no lo exponía. Ese límite se verificó y permanece como evidencia histórica del incremento. La review de Manuel del 13/11/2026 solicitó exponer el campeón persistido mediante un PR backend separado y leerlo desde el detalle. Se adopta esa alternativa; se retiran `TournamentFinishResponse`, el resultado separado y el bloqueo mutuo entre acciones.

**Decisión y justificación vigente.** El hijo solo se ofrece al Organizador dueño en InProgress, confirma mediante el diálogo nativo y envía `{ status: 'Finished' }`. Mantiene indicador propio de envío y carga del padre, manejo compartido de errores y notificación `updated` sin resultado para recargar. La API decide las precondiciones y el campeón; la UI no ofrece selector ni deduce un ganador desde inscripciones o batallas. El detalle tipa `champion: { id, nickname } | null` y presenta `detail.champion` para Finished. Así una recarga o consulta pública obtiene el resultado del servidor. El fallo del GET usa error/reintento habitual, exclusivamente GET.

**Dependencia backend.** La corrección frontend se verificó por HTTP contra los binarios conservados de `fix/OD2-127-campeon-detalle`, HEAD `0508eb8`, que implementan el contrato revisado. Sus commits no se incorporaron a esta rama: van en un PR backend aparte, con la sección de `GET /tournaments/{id}` de la especificación primero. El front se integró antes; mientras el GET no devuelva `champion`, la sección del campeón no se muestra y el resto del detalle funciona igual.

**Conceptos del curso.** Separación de comandos y consultas, contratos tipados, reutilización y persistencia del servidor como fuente del resultado.

**Evidencia.** Se conserva en PROGRESO la verificación histórica de la versión que usaba el PATCH. Para esta corrección pasaron build productivo y Prettier. En base aislada, el PATCH válido y dos GET públicos independientes devolvieron el mismo campeón; también se comprobaron los rechazos por batallas pendientes y rondas faltantes. Juan completó después el recorrido desde la UI (finalización, desistimiento, envío único, campeón tras recargar y recuperación del GET) contra esos binarios y actualizó las capturas del PR #71. La prueba en Suspendido queda pendiente de OD2-109/110.

**Propuesto por IA.** Codex implementó el modelo y conservación iniciales. A pedido de Manuel se descartaron esas decisiones y la coordinación de acciones, aceptando la lectura de resultados desde GET y el patrón compartido de Cancelar. No se cambió backend en esta rama. En la review final, Claude Code (con Manuel) actualizó esta evidencia al estado del PR.

## 2026-11-11 — Ranking público con filtros y cargas independientes (OD2-126)

**Problema.** Consultar el ranking global o por torneo sin exigir sesión, distinguiendo una consulta vacía de un error. Las opciones de torneo pueden fallar aunque el ranking global esté disponible, y las búsquedas sucesivas pueden responder fuera de orden.

**Alternativas consideradas.** Cargar ranking y catálogo juntos, haciendo depender la pantalla de ambas respuestas, o mantener sus estados y reintentos independientes. Para búsquedas sucesivas, mantener solicitudes simultáneas o cancelar la anterior con `switchMap`. Para reintentar, leer el formulario actual o conservar los filtros de la consulta fallida.

**Decisión y justificación.** Se separan las cargas para permitir consultar el ranking global y reintentar el catálogo por separado. `switchMap` cancela la consulta anterior y `takeUntilDestroyed` libera las suscripciones al salir. Se separan filtros editados y aplicados: Reintentar repite la consulta fallida. La ruta lazy es pública; el catálogo reutiliza `TournamentService.getAll()` y respeta la visibilidad que la API determina para la sesión. El formulario exige un entero positivo representable por el contrato HTTP, sin agregar un límite de negocio, y omite el torneo para la consulta global.

La API es la autoridad sobre participantes, orden, posiciones, ELO y estadísticas según [§3.14](especificacion-api.md#314-ranking). La tabla conserva los cinco valores recibidos sin ordenarlos ni recalcularlos. Ganadas y Perdidas son contadores globales, incluso al seleccionar un torneo; se aclara en pantalla para evitar interpretarlos como resultados exclusivos de ese torneo. Al iniciar una consulta o reintento se limpia la alerta anterior; el interceptor presenta el último rechazo con `message` y `details`. Los estados propios indican si falló el ranking o el catálogo, sin restaurar ni dar prioridad a un error anterior.

**Conceptos del curso.** Separación de presentación y acceso HTTP, reutilización mediante inyección de dependencias, programación reactiva, cancelación de solicitudes y modelado explícito de estados de interfaz.

**Evidencia.** Build de producción y verificación contra API real de filtros, correspondencia de tabla con HTTP, presentación del último rechazo y recuperación mediante reintentos independientes. Implementado en el [PR #68](https://github.com/IngSoft-DA2/255503-302873-308985/pull/68).

**Propuesto por IA.** Codex propuso e implementó cargas independientes, cancelación y filtros aplicados; se adoptaron para conservar la consulta global ante fallos del catálogo y repetir la búsqueda que falló. En la review de Manuel se descartó la restauración del error del ranking porque ocultaba el rechazo más reciente del catálogo, y se adoptó el manejo compartido existente. Se conservó `HttpParams` con inclusión condicional del torneo: al comprobar Angular, una propiedad presente con valor `undefined` se serializa y no equivale a omitirla. Se descartó, por ese motivo, sustituirlo por un objeto que pudiera contener esa propiedad indefinida.

## 2026-11-12 — Pantalla genérica de importación de skills (OD2-107)

**Problema.** La letra exige que un importador nuevo aparezca sin tocar el front. La pantalla no puede conocer de antemano ni los plugins ni sus parámetros.

**Alternativas.** Un formulario fijo por formato (JSON, XML), o uno armado con los metadatos que cada plugin declara en `GET /skill-importers`. Para los parámetros opcionales vacíos: mandarlos como cadena vacía u omitirlos. Para el cambio de plugin: conservar lo tipeado o reiniciar los controles. Para la lista: cargarla una vez o poder actualizarla.

**Decisión y justificación.**
- **Formulario desde metadatos.** El menú y un control por parámetro salen de lo que declara cada plugin, así que un plugin nuevo se ve al actualizar la lista, sin cambios en el front. Con formularios fijos habría que tocar la pantalla por cada importador, que es justo lo que la extensibilidad pide evitar.
- **Recreación de controles.** Al elegir otro importador se reinician los valores, el resultado y el error anterior: los parámetros de uno no tienen sentido en otro y se evita mandar valores ajenos.
- **Opcionales vacíos omitidos.** Solo se envían los parámetros declarados con valor; la API trata el ausente como no informado, y una cadena vacía podría validarse como un valor.
- **Actualización de importadores.** "Reintentar" y la recarga vuelven a pedir la lista y conservan el importador elegido si sigue instalado, para ver una incorporación en caliente sin recargar la página. El nombre se codifica en la URL.
- **Resultado.** Un 200 con todas las filas rechazadas es un resultado válido: se muestran las importadas y la tabla de rechazadas con su motivo. Los 400/404 los presenta el interceptor.

**Conceptos del curso.** Extensibilidad por metadatos, inversión de dependencias (la pantalla depende del contrato, no de cada plugin), estado con signals y manejo único de errores en el interceptor.

**Evidencia.** Importación completa contra la API real y alta en caliente de un plugin sin tocar el front, según el Demo del PR #70.

**Propuesto por IA.** Claude Code implementó la pantalla y esta entrada. Se aceptó el formulario desde metadatos, la recreación de controles y la omisión de opcionales vacíos; se descartó un formulario fijo por formato.

## 2026-11-13 — Gestión de skills obligatorias desde el detalle del torneo (OD2-122)

**Problema.** El Organizador dueño de un torneo Abierto tiene que elegir de 0 a 2 skills obligatorias. Una obligatoria que se desactivó después se puede conservar, porque la inhabilitación no es retroactiva (2.2 y 2.4). Los rechazos de la API tienen que verse con su motivo.

**Alternativas.**
- Lista de opciones: solo las skills activas, o las activas más las ya obligatorias.
- Selección después de guardar: copiarla a mano con un `effect`, o derivarla del torneo con `linkedSignal`.
- Reglas (máximo 2, jugadores sin la skill, torneo no Abierto): repetirlas en el cliente, o dejarlas en la API y mostrar sus rechazos.

**Decisión y justificación.**
- **Hijo del detalle.** `app-tournament-mandatory-skills` va en el lugar previsto en OD2-119 y solo se muestra al Organizador dueño con el torneo `Open`. Sigue el patrón de Cancelar y Generar ronda: recibe `tournament` y `loading`, y al tener éxito emite `updated` para que el padre ejecute `load()`.
- **Opciones = activas + ya obligatorias.** Con solo las activas, una obligatoria desactivada no aparecería en la lista y el `PUT` del conjunto la quitaría sin aviso. Las inactivas llevan la etiqueta «Inactiva».
- **`linkedSignal` para la selección.** El usuario la modifica, pero vuelve a lo guardado cada vez que el padre recarga el torneo, sin código de sincronización. Se respeta el orden de los clics, porque la API devuelve las obligatorias en el orden en que se definieron.
- **`PUT /tournaments/{id}/mandatory-skills` con el conjunto completo**, según [§3.7](especificacion-api.md#37-skills-obligatorias-de-un-torneo). El botón se deshabilita si la selección no cambió.
- **Reglas solo en la API.** El máximo de 2 se informa como ayuda junto a la lista. La API lo rechaza con un mensaje legible («como máximo 2»), y la alerta compartida muestra `message` y `details` de cada rechazo. Así se evita duplicar reglas que podrían desincronizarse.
- **Estados.** La carga del catálogo tiene estado de cargando, error con Reintentar y vacío; el guardado tiene indicador propio. La lista va en una caja con scroll porque el catálogo puede ser largo.

**Hallazgo del backend (fuera de este PR).** Con jugadores inscriptos, un pedido con 3 skills responde el 409 `PlayersMissingMandatorySkill` antes que el 400 del máximo. Por la frontera 400/409, la validación del pedido debería ir primero.

**Conceptos del curso.** Comunicación entre componentes con `input()` y `output()`, signals (`computed`, `linkedSignal`), inyección de dependencias, `PUT` idempotente sobre un sub-recurso, manejo de errores centralizado y el servidor como autoridad de las reglas.

**Evidencia.** `ng build` sin errores. Recorrido contra la API real el 13/11/2026:
- como Organizador dueño, el 409 que lista al jugador sin la skill y un guardado que conserva una obligatoria desactivada y suma una activa;
- como Administrador y como anónimo, la lista de obligatorias visible y el editor oculto.

Las capturas están en el [PR #73](https://github.com/IngSoft-DA2/255503-302873-308985/pull/73).

**Propuesto por IA.** Claude Code implementó la pantalla y esta entrada. Se aceptó listar las obligatorias inactivas, usar `linkedSignal` y dejar las reglas en la API. Se descartó bloquear en el cliente una tercera skill, porque la API ya la rechaza con un mensaje claro.

## 2026-11-13 — Consulta personal de turnos entre torneos (OD2-130)

**Problema y alternativas.** El inicio del Jugador necesita torneo, ronda, rival y acceso a cada batalla donde le toca lanzar. GET /battles exige un torneo y tiene un alcance de lectura más amplio. Consultarlo una vez por torneo o llamar GetDetail por resultado cargaría agregados e historial innecesarios. Modificar su obligatoriedad afectaría el contrato existente.

**Decisión.** El coordinador aprobó el contrato de [§3.11.1](especificacion-api.md#3111-mis-batallas-con-turno-od2-130) antes de implementar. Se agregó la colección personal con sesión Player, Pending + InProgress + participación efectiva + turno propio. Se conserva `myTurn` con omisión equivalente a true y se rechazan false, inválidos o valores múltiples; no se abre una consulta general de historial. Respuesta específica mínima, sin modificar `BattleSummaryResponse`: reutiliza el significado de id/tournamentId/round y playerId/nickname, agrega el nombre del torneo y selecciona al rival. Orden por tournamentId/round/id y no-store conforme a las consultas de torneos. Los filtros de sesión y rol se ejecutan antes de validar la query; playerId se rechaza y nunca selecciona a otro usuario.

**Diagnóstico y capas.** `Battle.CurrentParticipant` deriva el turno de PlaysFirst y Turns.Count; solo tiene sentido para esta consulta después de filtrar Pending. `BattleDetail` aporta torneo y ronda, pero no el nombre del torneo; `BattleSummaryResponse` aporta ambos participantes y ELO innecesario para el inicio. Se descartó reutilizar GetAll(predicate): WithAggregate carga todas las inscripciones, rondas, batallas y turnos. `ITournamentRepository.GetTurnBattles` realiza una proyección escalar desde Tournament → rondas → batallas, filtrando en SQL antes de materializar. DataAccess resuelve la navegación privada de rondas y la condición equivalente a CurrentParticipant mediante Count de turnos y PlaysFirst, sin invocar propiedades no traducibles dentro de LINQ SQL. Proyecta los datos del rival y del torneo en una consulta; sin Include del historial, carga de skills, consultas por fila ni indicador persistido. `TurnBattleData` vive en IDataAccess sin referencias hacia capas superiores; BattleService lo adapta a `PlayerTurnBattle` de IBusinessLogic, y Models construye la representación HTTP. No se cambian las rutas de escritura ni su carga del agregado.

**Conceptos del curso.** Separación entre consultas y comandos, cohesión de los casos de uso, inversión de dependencias y datos derivados sin redundancia. Las pruebas relacionales contrastan la proyección SQL con la regla de dominio en turnos pares/impares y con ambos valores de PlaysFirst.

**Fuentes y evidencia.** [OD2-130](https://manuelgarciaconde.atlassian.net/browse/OD2-130) y develop `15533e4`; contrato documental `ec9ccc9` anterior al primer rojo. Tres ciclos con un test nuevo por rojo: ruta ausente (404 → 200), myTurn=false (200 → 400) y caché ausente (headers agregados); rojo y verde separados, refactor posterior. Los casos adicionales que ya pasaban se registraron como cobertura. Suite completa **1363/1363**, build Release y formato aprobados. **53/53 líneas nuevas instrumentadas y 10/10 ramas nuevas** cubiertas. SQLite ejecuta la consulta en una sola sentencia sin materializar entidades; cubre estados alcanzados por transiciones de dominio, varios torneos y alternancia. SQL Server se verificó mediante la API Release `22b2644`: Newman **89 solicitudes / 206 aserciones / 0 fallos**, preparando usuarios, repertorios, torneos, inscripciones y turnos por endpoints. El primer intento Newman repitió una skill por un error del script de preparación; se corrigió la elección de skill, sin cambiar backend ni atribuir ese fallo a TDD. Excluir Suspendido al exigir InProgress sigue la respuesta del foro del 15/10, que deja el indicador a criterio del equipo; la prueba real de suspensión y reanudación espera la API de OD2-109/110.

**Propuesto por IA.** Codex redactó el diagnóstico y contrato, e implementó los ciclos TDD, consulta, DTOs y regresión a pedido de JMC. El coordinador aprobó el contrato y la exclusión técnica de torneos fuera de InProgress. Se aceptó la proyección específica y se descartaron cargas de agregados completos, consultas por fila y un indicador persistido de turno. En la review de Manuel (PR #74) se aceptó el código sin cambios; se reescribió §3.11.1 con la tabla Request/Responses del resto de la especificación y se corrigió la referencia a Suspendido, que sí tiene respuesta del foro.

## 2026-11-13 — Turnos propios en el inicio del Jugador (OD2-130, frontend)

**Problema.** La portada solo saludaba al usuario. El Jugador necesita identificar sus batallas con turno propio entre todos sus torneos y abrir cada detalle para lanzar.

**Alternativas.** Consultar y presentar todo en Home o delegar el indicador en un hijo; consultar batallas por cada torneo o consumir la colección personal acordada; mantener la última lista al fallar o diferenciar carga, error y respuesta vacía. Se eligió un hijo pequeño, una sola consulta personal y estados explícitos para mantener sencilla la portada y evitar confundir un error con ausencia de tareas.

**Decisión.** Home conserva el saludo y solo instancia PlayerTurnBattlesComponent para Player. Anónimo, Administrador y Organizador no instancian el hijo ni consultan la colección personal. BattleService agrega getMyTurnBattles usando environment, HttpClient e interceptores existentes, sin cambiar sus consumidores. El modelo refleja exactamente el contrato §3.11.1 del incremento backend; se presentan torneo, número de ronda y rival en el orden recibido, sin calcular turno, rival o elegibilidad ni agregar filtros o controles de lanzamiento. Los enlaces `/battles/{id}?tournamentId={tournamentId}` conservan la navegación del detalle existente. La lista indica turno, sin prometer una skill disponible en el repertorio.

**Actualización y sesión.** Se consulta al crear el hijo y mediante Actualizar; volver desde una batalla al inicio crea una nueva lectura. Un estado discriminado distingue carga, error y resultados, con mensaje vacío solo para un array vacío confirmado. Durante la petición se muestra indicador y se bloquea Actualizar. Reintentar repite solo GET; el interceptor y la alerta compartida muestran message y details, que se limpian al volver a consultar. switchMap cancela lecturas anteriores por actualización o cambio de token/rol; takeUntilDestroyed las termina al salir. No se conservan resultados en un servicio ni se usa polling o caché propia.

**Conceptos del curso.** Composición de componentes, responsabilidad única, contratos tipados, reutilización de servicios HTTP y errores, programación reactiva y gestión del ciclo de vida de suscripciones.

**Evidencia local.** Commits separados de estructura/presentación y servicio/estados, sin atribuir TDD al frontend. Build productivo y Prettier de los seis archivos afectados aprobados. Se recorrió la UI contra SQL Server aislado y API conservada del backend `bd6d04b` (mismo árbol src que los binarios Release `22b2644`): dos filas correspondientes al GET, orden/ronda/rival y ambas navegaciones; lanzamiento desde el detalle existente y regreso con la batalla ya ausente; Actualizar con carga/bloqueo y una sola lectura; error 503 provocado exclusivamente en el proxy de lecturas, message/details visibles y recuperación con Reintentar; jugador distinto sin turnos, actualización vacía, cierre de sesión y portadas de los otros roles sin indicador ni consulta personal. La revisión de consola devolvió cero avisos/errores capturados; los rechazos provocados se registraron aparte. No se provocó una carrera simultánea entre dos respuestas: su cancelación se revisó en el código. Captura real del inicio antes de lanzar: [dos torneos con turno propio](capturas/od2-130-inicio-jugador.jpg).

**Límite.** No se modificaron backend, lanzamiento, fallo, migraciones ni otras pantallas. Las batallas de torneos Suspendidos no aparecen porque la API las excluye (foro del 15/10); la prueba con un torneo suspendido espera OD2-109/110.

**Propuesto por IA.** Codex propuso e implementó el hijo, modelo y método de consulta, cancelación por sesión/actualización y estados explícitos, siguiendo el contrato aprobado por el coordinador y las convenciones de ranking/errores existentes. Se adoptaron para mantener Home sencillo y evitar resultados anteriores; se descartaron consultas por torneo, cálculo de turnos en el navegador y caché propia. En la review de Manuel (PR #75) se aceptó el código sin cambios y se integró con develop después del merge del backend (PR #74).

## 2026-11-14 — Suspender y reanudar un torneo (OD2-109)

**Problema.** El Ob2 agrega el estado Suspendido: el Organizador suspende su torneo ante un imprevisto, indicando el motivo, y después lo reanuda; el Administrador puede cancelarlo también mientras está suspendido. Había que decidir cómo se expresan las transiciones nuevas en la API, quién autoriza cada una, dónde vive el motivo y qué se ve del torneo suspendido. El ticket estaba asignado a Rodríguez sin rama ni PR a cinco días de la entrega; por la regla anti-bloqueo 2 se reasignó a Manuel, que era su 2.º dueño.

**Alternativas.**
- *Endpoints de acción* (`POST /tournaments/{id}/suspend` y `/resume`) contra *el mismo `PATCH` de estado* que ya usan cancelar y finalizar.
- *Autorización por atributo en cada endpoint* contra *autorización según el estado destino, en el servicio* (D9 del plan del Ob2).
- *Motivo solo en la auditoría* contra *motivo como dato del torneo*.
- En el servicio, *un método por transición en la interfaz* (`Suspend`, `Resume`) contra *un parámetro `reason` opcional en `SetStatus`*.

**Decisión y justificación.**
- **Mismo `PATCH /tournaments/{id}`**, con `{ "status": "Suspended", "reason": "…" }` para suspender y `{ "status": "InProgress" }` para reanudar. Es el criterio de 2026-10-03 (cambios de estado con `PATCH`, sin verbos en la URI) y mantiene un único punto de entrada para el ciclo de vida del torneo. `InProgress` deja de ser un destino inválido: antes se rechazaba con 400 porque solo lo ponía la primera ronda; ahora, sobre un torneo que no está Suspendido, responde 409 `TournamentNotSuspended`. Open sigue siendo 400.
- **D9: autorización según el estado destino, en `TournamentService.SetStatus`.** Un atributo por endpoint no alcanza porque el endpoint es el mismo para todas las transiciones. Cancelar es del Administrador, también desde Suspendido; finalizar, suspender y reanudar son del Organizador dueño (`EnsureOrganizedBy`). Las tres comparten el camino que ya tenía finalizar, y la transición se elige con un `switch` sobre el estado destino.
- **El motivo es un dato del torneo** (`SuspensionReason`, recortado, de 10 a 200 caracteres, columna `nvarchar(200)` nula), como pide el foro del 15/10; la auditoría lo repite. Se valida en `Tournament.Suspend(reason)` con `TrimmedWithLengthBetween`, como el resto de los textos del dominio. `Resume()` y `Cancel()` lo borran: el campo solo tiene valor mientras el torneo está Suspendido, y la historia queda en la auditoría, que guarda el motivo al suspender. La cancelación desde Suspendido no lo repite.
- **`SetStatus(id, status, actor, reason = null)`.** Un parámetro opcional deja intactos a todos los llamadores de cancelar y finalizar; un método por transición obligaba al controller a elegir el método según el body, es decir, a tener lógica. El costo: los `Setup` de Moq sobre la interfaz tienen que pasar el `null` de forma explícita, porque un árbol de expresión no admite argumentos opcionales.
- **Lectura.** Listado, detalle y respuesta del `PATCH` exponen `suspensionReason` solo cuando hay motivo (`JsonIgnore WhenWritingNull`, como `champion`). Es el nombre que el front ya leía desde OD2-119 (entrada del 2026-11-06). El anónimo ve el torneo Suspendido con su estado real y el filtro `status=Suspended` funciona sin cambios en la consulta, porque la visibilidad solo oculta los Cancelados.
- **Auditoría.** La descripción dice qué cambió y el motivo dice por qué (foro del 15/10): "Se cambió el estado del torneo: En curso → Suspendido. Motivo: …." La reanudación registra "Suspendido → En curso". Se guarda en la misma transacción que el cambio de estado, con el mecanismo de E5-1.
- Fuera de alcance: lo que se bloquea mientras el torneo está Suspendido (lanzar skill, fallar batalla) es OD2-110 y la pantalla es OD2-111. Generar rondas y finalizar ya quedan bloqueados porque exigen Open o En curso.

**Conceptos del curso.** Reglas de transición en la entidad (experto en información) y validación en el dominio; autorización en el servicio según el caso de uso; contrato REST uniforme (recurso y `PATCH`, sin verbos en la URI); frontera 400/409 (motivo inválido = 400, transición que choca con el estado = 409); una excepción por motivo (`TournamentNotSuspendedException`, 409).

**Evidencia.** TDD con un test por commit rojo, desde `9279e77`: 13 ciclos rojo/verde. Dominio (6): suspender, solo desde En curso, largo del motivo, reanudar, solo desde Suspendido y cancelar borra el motivo (lo agregó la revisión previa al PR: la especificación decía que el campo no aparece fuera de Suspended y el código lo conservaba al cancelar). Servicio (2): el dueño suspende con auditoría y el dueño reanuda. API (4): el controller pasa el motivo, y la respuesta del `PATCH`, el listado y el detalle lo muestran. DataAccess (1): largo 200 del mapeo. Los casos que ya pasaban se commitearon como `test:` sin sufijo. Un ajuste: el verde de "reanudar" en el servicio rompió dos `DataRow` de `TournamentRoundsIntegrationTests` que esperaban 400 para `InProgress`; se detectó al correr la suite completa y se actualizó en un commit aparte. Suite completa **1400/1400**, `dotnet format --verify-no-changes` sin cambios, **50/50 líneas nuevas instrumentadas y 14/14 ramas** cubiertas. Los scripts de `Datos/sql` se regeneraron con la columna nueva y `FarmeORT-datos.sql` se cargó en una base nueva de SQL Server. Migración `AddTournamentSuspensionReason`, solo la columna, aplicada a SQL Server local. Newman contra la API local con SQL Server: `rounds` **89 requests / 232 aserciones / 0 fallos** (suma 17 casos de suspensión y reanudación y adapta los dos de `InProgress`), `tournaments` 108 / 318 / 0 y `audit-logs` 32 / 69 / 0. Contrato en [§3.10.1](especificacion-api.md#3101-suspender-y-reanudar-un-torneo-od2-109).

**Review del PR #76.** Codex señaló que `JsonStringEnumConverter` acepta números y que un `status` fuera del enum (por ejemplo 999) caía en la rama por defecto del `switch` de `SetStatus` y finalizaba el torneo. Se aceptó: un test rojo lo reproduce y el arreglo valida el estado destino antes de elegir la transición, con 400 para cualquier valor que no sea Cancelled, Finished, Suspended o InProgress.

**Diagrama de estados.** El checklist del ticket pedía el diagrama de estados del torneo, que no existía. Se generó con la API de Astah: [estados-torneo.asta](diagramas/estados-torneo.asta) y su exportación [estados-torneo.png](diagramas/estados-torneo.png). Sigue la notación del teórico (Módulo 5, Ambler): cada transición se rotula `evento [guarda] / métodos invocados`, y los métodos son los de `Tournament` (`Start`, `AddRound`, `Finish`, `Suspend`, `Resume`, `Cancel`). Quién dispara cada transición (D9) va en la nota y no en la etiqueta, porque un rol entre paréntesis se leería como parámetro del evento. La transición inicial no lleva etiqueta, como en la figura 1 de Ambler. No hay estado final: Finalizado y Cancelado no tienen salidas, pero el torneo sigue existiendo y se puede consultar. La primera versión ponía el rol entre paréntesis y las acciones en texto libre; Manuel pidió ajustarla a la notación del curso.

**Propuesto por IA.** Claude (Claude Code) propuso el parámetro opcional en lugar de dos métodos nuevos y borrar el motivo al salir de Suspendido (al reanudar y al cancelar), y escribió los ciclos TDD, la migración, la especificación y los casos de Postman a pedido de Manuel. Se aceptó todo. Se descartaron los endpoints de acción y la autorización por atributo. D9 y el nombre `suspensionReason` ya estaban decididos (plan del Ob2 y OD2-119).

## 2026-11-14 — Índice compuesto para consultar auditoría (OD2-152)

**Problema y alternativa.** Find filtra por tipo de entidad, identificador y rango UTC `[from, to)`. Sin un índice para esa combinación, el crecimiento del historial puede requerir recorrer la tabla. Se consideró indexar solo OccurredAt; se eligieron primero las dos igualdades, EntityType y EntityId, y luego OccurredAt para acotar el rango de esa entidad. El índice es no único: varios eventos pueden compartir entidad e instante. No se agregaron columnas, includes u otros índices, ni se modificó la consulta, su proyección o su orden OccurredAt DESC / Id ASC.

**Implementación y evidencia.** Un único test relacional nuevo inspecciona el índice físico de SQLite y el orden de columnas: rojo `05315bc` (esperaba 1, encontró 0) y verde `f0f8991`, con 15 pruebas del repositorio aprobadas. Migración `20261114163220_AddAuditLogEntityRangeIndex`: Up solo crea el índice y Down lo retira. Parte de develop `1c15538`, que ya contiene el PR #76; el snapshot conserva SuspensionReason. EF no detecta cambios de modelo pendientes.

**Resultado observado.** En una misma base SQL Server aislada se cargaron por SQL **300009 auditorías sintéticas**, distribuidas entre dos tipos, 2000 IDs y un mes, con casos de extremos y empate. Se capturó el SQL y los parámetros reales de AuditLogRepository.Find y se repitió exactamente su proyección/orden con planes reales y STATISTICS IO de sesión. Para Skill/42 entre 15/10/2026 12:00 UTC y 16/10/2026 12:00 UTC, el acceso cambió de **Clustered Index Scan + Sort, 16730 lecturas lógicas**, a **Index Seek del índice nuevo + búsquedas en PK + Sort, 28 lecturas lógicas**. Las siete filas, sus valores y orden coinciden; los hashes SHA256 de todos los registros y de la proyección bruta permanecen iguales. El índice físico tiene las tres claves en el orden pedido, sin unicidad ni includes. No hubo hints, cambios de consulta ni limpieza de cachés o configuración global. La mejora se refiere a esta consulta selectiva y distribución, no a todos los posibles rangos; el ordenamiento final permanece.

**Regresión y entrega.** Suite backend **1401/1401**, build Release, formato y diff check aprobados. Las **2/2 líneas nuevas instrumentables** del modelo están cubiertas, sin ramas nuevas; migraciones/snapshot excluidos de cobertura, sin atribuirles porcentajes. La API contra QA devolvió las mismas siete filas, vacío y 401. Los scripts SQL se regeneraron conservando el seed oficial (solo nuevos salts); su instalación completa y Newman en otra base QA limpia dieron **757 solicitudes / 1993 aserciones / 0 fallos**. La separación evita que el historial sintético colisione con las expectativas de un único evento de la colección demo. Planes, logs y arnés temporal quedan ignorados en TestResults. OD2-144 deberá realizar el corte final tras las migraciones restantes. La implementación se presentó en el [PR #77](https://github.com/IngSoft-DA2/255503-302873-308985/pull/77) y recibió la revisión técnica de Manuel García Conde (`manuelgcn`).

**Conceptos y participación de IA.** Índices compuestos según predicados de igualdad/rango, integridad del esquema por migraciones y verificación empírica del plan sin depender del optimizador en el test estable. Codex implementó el índice solicitado y su prueba, generó la migración y preparó la comparación reproducible con datos expresamente sintéticos. Se siguió la elección de columnas del ticket; se descartaron un índice por fecha sola, cambios en Find e índices forzados.

## 2026-11-14 — Cambiar la contraseña cierra las sesiones del usuario (OD2-153)

**Problema:** las sesiones no vencen (2026-09-30). Cuando el Administrador cambiaba la contraseña de un usuario con `PUT /users/{id}`, `UserService.Update` guardaba el hash nuevo y nada más, así que el token que el usuario ya tenía seguía valiendo. Si la contraseña se cambia porque la cuenta quedó comprometida, quien tiene el token sigue adentro. La baja (`Delete`) ya revocaba las sesiones.

**Alternativas:**
1. Revocar todas las sesiones del usuario cuando el request trae una contraseña nueva.
2. Revocarlas ante cualquier modificación del usuario, también al cambiar el rol o el email.
3. Agregar expiración a las sesiones.
4. Dejarlo como está, porque la letra no lo pide.

**Decisión y justificación:** la 1, con `sessions.RemoveByUserId(target.Id)`, el mismo método que usa la baja.
- La revocación va después de `_repository.Update(target)`. Si una regla rechaza el cambio (duplicado, compromisos activos, política de contraseña), las sesiones quedan como estaban.
- Sin contraseña en el body (omitida o `null`) no se revoca nada, porque editar el nombre no tiene por qué sacar al usuario. El front ya omite `password` cuando el campo queda vacío.
- La 2 no hace falta: `SessionService.GetUserByToken` lee el usuario guardado en cada request, así que un cambio de rol rige desde el request siguiente sin cerrar la sesión.
- La 3 cambia el contrato de las sesiones y la letra no la pide (YAGNI, igual que el 2026-09-30).
- La sesión del Administrador que hace el cambio no se toca. Su propia contraseña no la puede cambiar por este endpoint (`SelfModification`).
- El front no cambia: el próximo request del usuario da 401 y `errorInterceptor` lo manda al login.
- Igual que en la baja, son dos escrituras separadas. Si falla la segunda, la contraseña ya cambió y la API responde 500; repetir el cambio revoca las sesiones.

**Propuesta de IA:** el problema y el arreglo salieron de la auditoría de Claude Code del 13/11 (hallazgo 2). Manuel lo confirmó y se aceptó tal cual; la alternativa 2 también la descartó la IA.

**Conceptos del curso:** sesiones con estado en el servidor (a diferencia de un JWT, se pueden revocar), mínimo privilegio, reutilización de `ISessionRepository.RemoveByUserId` e inyección por interfaz, y validar todo lo que puede fallar antes de modificar.

**Evidencia:** `src/FarmeORT.BusinessLogic/UserService.cs` (`Update`). Refactor del mock en `71f4332`, rojo en `905a0b6` (`Update_NewPasswordRevokesTheTargetUserSessions`: se esperaba una llamada a `RemoveByUserId(7)` y hubo 0) y verde en `ff74d54`. Cobertura en `99912c1` (sin contraseña no se toca ninguna sesión) y `d7b45cd` (por HTTP, el token previo da 401 y el del Administrador sigue valiendo; sin el arreglo falla la fila con contraseña). En Postman, la carpeta `users` suma "Token previo revocado tras el cambio de contraseña" (401) y "Sin cambio de contraseña el token sigue valiendo" (200); "Nueva contraseña permite login" guarda el token nuevo para "Eliminar como Player". newman contra SQL Server: 39 requests, 109 aserciones, 0 fallos. Suite backend: 1405/1405.

## 2026-11-14 — Altas simultáneas con el mismo valor único responden 409 (OD2-154)

**Problema:** `SkillService`, `TournamentService` y `UserService` primero preguntan `ExistsBy...` y después guardan. Si dos pedidos pasan la pregunta al mismo tiempo, el índice único de la base rechaza al segundo, y esa `DbUpdateException` llegaba al `ExceptionFilter` como 500 "Ocurrió un error inesperado" en vez del 409 con el motivo. En una importación, ese 500 cortaba todo el lote, porque `SkillImportService` solo deja seguir con `ValidationException` y `BusinessRuleException`. Los datos nunca quedaban mal, porque el índice ya los protegía; lo que estaba mal era la respuesta.

**Alternativas:**
1. En cada repositorio, atrapar la `DbUpdateException` solo si el valor ya existe (`catch ... when (ExistsByX(...))`) y lanzar la excepción de dominio. Es el patrón de `EloRuleRepository` (OD2-101).
2. Ampliar la traducción de `FarmeORTContext.SaveChanges`, que hoy reconoce solo el índice de inscripciones aceptadas, por número de error y nombre de índice de cada proveedor.
3. Serializar las altas con un bloqueo o con una transacción `SERIALIZABLE`.
4. Reintentar el alta.

**Decisión y justificación:** la 1.
- Cada repositorio conoce su regla de unicidad y ya tiene la consulta (`ExistsByCode`, `ExistsByEmail`, `ExistsByNickname`). El filtro vuelve a preguntar después del fallo: si el valor existe, el fallo fue el índice y se lanza `SkillCodeAlreadyExists`, `TournamentCodeAlreadyExists`, `EmailAlreadyInUse` o `NicknameAlreadyInUse`, con el mismo mensaje que da el servicio. Si no existe, la excepción sigue como estaba (500), así que un fallo ajeno no se esconde como 409. Se respeta la decisión de OD2-96 de no traducir en forma amplia.
- La 2 ataría la regla a los textos de diagnóstico de SQL Server y de SQLite para tres tablas más, como ya pasa con las inscripciones. La 3 frena todas las altas para resolver un caso raro. La 4 no tiene sentido: el segundo pedido tiene que perder.
- `TournamentRepository.Update` también pasa por el filtro. Los conflictos de versión no llegan ahí, porque el contexto ya los convirtió en `ConcurrentModificationException`, que no es una `DbUpdateException`.
- En la importación no hace falta limpiar nada a mano: `TransactionRunner` revierte y hace `ChangeTracker.Clear()` cuando la skill falla, y la siguiente se guarda sola.
- El test de OD2-96 `RealUserUniqueConstraintRemainsAnUntranslatedDatabaseFailure` pasaba por `UserRepository` para comprobar que el contexto no confunde otra unicidad con una inscripción duplicada. Ahora guarda directo con el contexto, que es lo que verifica; la traducción del repositorio la cubre su propio test.

**Propuesta de IA:** el problema y el arreglo salieron de la auditoría de Claude Code del 13/11 (hallazgo 3). Se aceptaron tal cual. El cambio del test de OD2-96 también lo propuso la IA, para no perder lo que ese test cuida; lo revisa Ciapessoni, su autor.

**Conceptos del curso:** concurrencia optimista e integridad declarativa (el índice único es la garantía real y el chequeo del servicio es un atajo para el mensaje), la frontera 400/409, el contrato uniforme de errores, alta cohesión (cada repositorio traduce su propia regla) y no esconder fallos ajenos.

**Evidencia:** `SkillRepository`, `TournamentRepository` y `UserRepository` (método privado `SaveChanges`). Un ciclo por repositorio, con un test Sqlite que inserta el duplicado sin pasar por el chequeo del servicio y prueba el alta y la modificación:
- skills: rojo `29caba5` y verde `1757597`;
- torneos: rojo `16973e5` y verde `2b7e470`;
- usuarios, con email y nickname: refactor del test de OD2-96 en `876bed5`, rojo `f60d608` y verde `b4ced71`.

Cada rojo falló con `DbUpdateException` en lugar de la excepción de dominio. En `6a01f62`, `SkillImportPersistenceTests` simula la carrera en la segunda de tres skills: queda rechazada con su motivo, las otras dos se importan con su auditoría, y sin el arreglo el lote se corta con `UNIQUE constraint failed: Skills.Code`.

Contra SQL Server real, con 12 `POST /skills` en paralelo con el mismo código, 5 rondas y la API recién arrancada:
- con el repositorio de `develop`, la primera ronda dio 1 × 201, 4 × 409 y **7 × 500**;
- con el arreglo, las cinco rondas dieron 1 × 201 y 11 × 409 `SkillCodeAlreadyExists`, sin ningún 500.

Por HTTP, un 409 del repositorio no se distingue de uno del chequeo del servicio. En otra ronda en frío con el arreglo (1 × 201 y 11 × 409), el log de la API registró al menos 7 `Cannot insert duplicate key row in object 'dbo.Skills' with unique index 'IX_Skills_Code'` (error 2601) del mismo código. Así que esos 409 salieron de la traducción nueva y no del chequeo previo.

newman contra SQL Server, sin fallos: `skills` (61 requests), `tournaments` (108), `users` (37), `players` (50) y `skill-importers` (11). Suite backend: 1410/1410.

## 2026-11-15 — Suspender, reanudar y cancelar desde el detalle del torneo (OD2-111)

**Problema.** El Organizador dueño tiene que poder suspender (con motivo) y reanudar su torneo desde el front, el Administrador tiene que poder cancelarlo también desde Suspendido, y cualquiera, incluido el anónimo, tiene que ver el estado Suspendido y su motivo en el listado y en el detalle (OD2-109, 3.10.1).

**Alternativas.** Para el motivo se descartó `prompt()`: no permite mostrar los límites ni validar antes de enviar, y la letra pide indicar el motivo del rechazo. Se descartó también un único componente con suspender y reanudar: el detalle ya usa un hijo por acción (Cancelar, Finalizar, Generar ronda) y el PR #71 fijó ese patrón.

**Decisión y justificación.** Dos hijos nuevos con el mismo contrato que Cancelar y Finalizar (`tournament`, `loading`, `updated`, confirmación nativa, errores en la alerta compartida y recarga del padre):
- `TournamentSuspendComponent`, solo para el Organizador dueño en En curso: un campo de motivo que cuenta los caracteres sin los espacios de los extremos, porque la API recorta antes de medir; el botón queda deshabilitado fuera de 10–200 y se envía el texto recortado.
- `TournamentResumeComponent`, solo en Suspendido: un botón.

Cada uno se monta según el estado, así que al cambiar de estado el campo del motivo vuelve a empezar vacío. El Cancelar del Administrador ya incluía Suspendido. La lectura del estado y del motivo (`TournamentStatusComponent`) ya estaba en el listado y el detalle; se agregó Suspendido a los estados del filtro, porque la API acepta `status=Suspended`. La API sigue siendo la autoridad: el 409 de un torneo que cambió de estado en otra pestaña se muestra con su `message`.

**Conceptos del curso.** Componentes contenedor y presentacional, input/output, validación en el cliente que replica la del servidor sin reemplazarla, y estados del torneo como máquina de estados (diagrama de estados de 3.10.1).

**Evidencia.** `ng build` y Prettier sin errores. Contra la API real, con dos torneos En curso armados para la prueba:
- Organizador dueño: la validación del motivo (5/200 marca el campo inválido), desistir de la confirmación sin request, suspender con el motivo recortado, reanudar, y el 409 `TournamentNotInProgress` al suspender un torneo ya suspendido desde otra pestaña.
- Administrador: cancelar un torneo Suspendido.
- Anónimo: el filtro Suspendido y el detalle muestran estado y motivo, sin acciones.

**Propuesto por IA.** Claude Code (con Manuel) implementó los dos componentes, el filtro y esta entrada, siguiendo el patrón de Cancelar y Finalizar. Se quitaron los comentarios que dejaban el filtro y las acciones pendientes de OD2-109 y OD2-111.

## 2026-11-15 — Inscribirse, cancelar y consultar inscripciones desde el front (OD2-123)

**Problema.** 1.5 es funcionalidad `*` y el video se graba desde Angular, mostrando desde la UI los rechazos de negocio del backend (supuesto vigente del foro del Ob2). Además, el detalle del torneo trae los jugadores con su id de usuario, pero el `PATCH` de cancelación necesita el id de la inscripción.

**Alternativas.** (a) Mostrar "Inscribirme" solo si el torneo está Abierto, hay cupo y el jugador no está inscripto. (b) Mostrar siempre los botones al Jugador y dejar que la API decida. Para el id de la inscripción: (c) agregar el id al detalle del torneo en el backend, o (d) consultar `GET /registrations?tournamentId={id}&status=Accepted` con el token del Jugador, que por alcance devuelve solo las propias.

**Decisión.** Se eligieron (b) y (d), sin tocar el backend. Con (a), tres de los cuatro rechazos de la letra (torneo no Abierto, ya inscripto, cupo lleno) no se podrían mostrar en el video, y el front duplicaría reglas que viven en `Tournament.Register`. Es el mismo criterio que lanzar skill (OD2-128): la tarjeta "Tu inscripción" avisa, si el torneo no está Abierto, que la API va a rechazar el pedido, y el rechazo se ve en la alerta global con `message` y `details`. "Cancelar inscripción" aparece solo si hay una inscripción Aceptada propia, pide confirmación y, al terminar, el detalle se recarga con `(updated)="load()"`. Cancelar una inscripción ajena (403 `NotRegistrationOwner`) no se puede provocar desde la UI, porque el front solo cancela la propia; queda en Postman.

La consulta 1.6 está en `/registrations`, con guard para los tres roles. Todos los filtros son opcionales: carga sin filtros al entrar, y el alcance lo resuelve la API. El filtro de torneo ofrece todos los torneos, así que un Organizador que elige uno ajeno ve el 403 `NotTournamentOrganizer` con su motivo. Antes de consultar, el front valida que "hasta" no sea anterior a "desde".

**Conceptos del curso.** Componentes padre e hijo con `input`/`output` (el detalle es el padre y la tarjeta de inscripción el hijo); servicio inyectado que encapsula HTTP; las reglas de negocio quedan en el dominio (el front no las duplica); un único manejo de errores con interceptor.

**Evidencia.** `ng build` sin errores. Se recorrió contra la API local y SQL Server con datos de demo: inscribirse, el rechazo por ya inscripto, cancelar (con confirmación aceptada y rechazada) y reinscribirse; los rechazos por skills obligatorias faltantes, cupo lleno y torneo En curso, tanto al inscribirse como al cancelar; y "no cancelable", cancelando desde una tarjeta desactualizada una inscripción que ya se había cancelado por fuera, como pasaría con dos pestañas. En 1.6, el Jugador ve solo las propias; el Organizador, las de sus torneos y el 403 por un torneo ajeno; el Administrador, todas. También se probaron los filtros por estado, torneo y fechas, el rango inválido y el estado vacío. En la consola solo aparecen los rechazos provocados. Las capturas están en el PR.

**Skills faltantes con nombre.** El mensaje de `MandatorySkillsNotDeclared` lista los ids que faltan (especificación 3.8), pero el detalle muestra las skills por nombre y código, así que el id solo no se puede relacionar con la skill. A pedido de Manuel, cuando llega ese rechazo la tarjeta toma los ids del mensaje y agrega como `details` el nombre y el código de esas skills, sacados del `mandatorySkills` del detalle que ya está cargado. Alternativas descartadas: pedir el repertorio del jugador y calcular las faltantes, que es un request más y repite la regla de `Tournament.Register`; o cambiar el mensaje en el backend, fuera del alcance de un ticket de front. Si el formato del mensaje cambiara, no se encontraría ningún id y se vería solo el mensaje de la API. Se verificó con una obligatoria declarada y otra sin declarar: el rechazo nombra solo la que falta, y los demás rechazos siguen sin `details`.

**Review de Juan Ciapessoni (PR #83).** Pidió dos cambios en la recuperación de errores, y se hicieron los dos:
- Si falla la carga de torneos del filtro de 1.6, ahora se avisa debajo del selector, con un botón para reintentar solo esa carga sin perder los filtros elegidos.
- "Reintentar" en la tarjeta de inscripción limpia la alerta del intento anterior.

Se verificaron provocando en el navegador el fallo de cada GET por separado y recuperando sin recargar la página. Su observación no bloqueante, que nombrar las skills por los ids del mensaje queda acoplado a ese texto, quedó anotada como `shortcut:` en el código, además de en esta entrada.

**Propuesto por IA.** Claude (Claude Code) propuso dejar los botones visibles y que decida la API, obtener el id con la consulta de 1.6 en lugar de cambiar el backend, el filtro de torneo con todos los torneos y cómo nombrar las skills faltantes, y escribió el código a pedido de Manuel, que eligió mostrar esos nombres. Se descartaron ocultar los botones por estado y agregar el id de la inscripción al detalle.

## 2026-11-15 — Bloqueos de un torneo Suspendido y continuidad de sus batallas (OD2-110)

**Problema.** El estado Suspendido ya existía (OD2-109), pero la API seguía permitiendo lanzar skills y fallar batallas en un torneo suspendido. Había que rechazar ambas operaciones con el motivo de la suspensión, conservar la batalla y sus turnos, y dejar explícito que rondas, finalización, modificación y skills obligatorias ya quedaban bloqueadas.

**Alternativas.**
- *Un guard por endpoint en el controller* contra *un guard en el dominio* (`Tournament.EnsureIsNotSuspended`), reutilizable por los casos de uso y alineado con las transiciones existentes.
- *Validar el estado antes de la participación/turno* contra *validar primero participación/turno y autorización*. Se eligió lo segundo para no cambiar los códigos ya documentados: un ajeno sigue recibiendo 403 `NotBattleParticipant`, el jugador sin turno 409 `NotYourTurn` y un Organizador ajeno 403 `NotTournamentOrganizer`, aunque el torneo esté Suspendido.
- *Reutilizar `TournamentNotInProgress` para todos los bloqueos* contra *una excepción propia* (`TournamentSuspendedException`, 409 `TournamentSuspended`). Se eligió la segunda para que el cliente distinga la suspensión de una batalla no Pending y reciba el motivo.

**Decisión y justificación.** `Tournament.EnsureIsNotSuspended(operation)` lanza `TournamentSuspendedException` (409, `error: "TournamentSuspended"`) con un mensaje que incluye el motivo guardado. `BattleService.CastSkill` valida primero `Battle.EnsureCanBeCastBy` (participación, turno y estado de la batalla) y luego la suspensión, antes de tocar repertorio o turnos; `BattleService.Resolve` valida primero `EnsureOrganizedBy` y luego la suspensión. La asimetría es a propósito: al lanzar, la participación (403) y el turno se resuelven en la misma guarda que el estado de la batalla, y van antes de la suspensión para no cambiar esos códigos; al fallar, la autorización es del torneo y la suspensión va antes de tocar la batalla, así que un segundo fallo de una batalla Finished en un torneo Suspendido responde `TournamentSuspended` y no `BattleNotResolvable`. Alinearlo exigía sacar `EnsureIsResolvable` de `Battle.Resolve` sin ganar nada para el cliente, que igual no puede fallar mientras dure la suspensión. `Battle.Cast` repite `EnsureCanBeCastBy` para que la batalla nunca acepte un turno inválido, la llame quien la llame. Así se conservan las precedencias y no se persiste nada: ni turno, ni estado Finished, ni ELO, ni eliminación. No hay migración. Rondas y finalización siguen respondiendo 409 `TournamentNotInProgress`; modificar el torneo o sus obligatorias, 409 `TournamentNotOpen`; los compromisos activos siguen bloqueando la baja o el cambio de rol. Suspender y reanudar no alteran turnos, estado de batallas ni inscripciones.

**Conceptos del curso.** Guardas de estado en el dominio (experto en información), excepción de regla de negocio con su código HTTP, frontera 400/409, precedencia explícita de validaciones y TDD con un test rojo por commit.

**Evidencia.** Tres ciclos rojo/verde (lanzar, precedencia de participación/turno y fallar), tests de regresión para rondas, finalización, modificación, obligatorias y compromisos activos, y tres pruebas HTTP de integración. Commits `d5b3438`, `41f7cce`, `779be38`, `4f299d3`, `f5e7303`, `8c5c8c4`, `9f530fb`, `a3ef6e7`, `3ba9792`, `32be920` y `0d527af`. Suite completa **1421/1421**, `dotnet format --verify-no-changes` y build Release aprobados. Cobertura: todas las líneas nuevas instrumentadas del guard, `Battle.EnsureCanBeCastBy`, `BattleService` y la excepción están cubiertas; el guard tiene ambas ramas de estado y de motivo. Newman `battles` contra la API local temporal con SQLite: **129 solicitudes / 337 aserciones / 0 fallos**, incluidos los 409 de lanzar, fallar, generar ronda y finalizar, y la continuidad tras reanudar. Al cerrar el PR, con `develop` integrado: suite completa **1434/1434**, `dotnet format --verify-no-changes` y build Release aprobados, y Newman contra la API local con **SQL Server Express** (base descartable `FarmeORT_OD2110`, migrada con `dotnet ef database update`): `battles` **129 / 337 / 0 fallos**, `tournaments` **108 / 318 / 0** y `rounds` **89 / 232 / 0**. Contrato en [§3.10.1](especificacion-api.md#3101-suspender-y-reanudar-un-torneo-od2-109), [§3.12](especificacion-api.md#312-turnos-lanzar-skill) y [§3.13](especificacion-api.md#313-fallo-de-la-batalla).

**Diagramas.** Las guardas nuevas cambian la secuencia y el orden de los rechazos, así que se actualizaron los diagramas existentes (Juan Ciapessoni lo pidió en la review del PR #85):
- [Lanzar una skill](diagramas/secuencia-lanzar-skill.png): después de `GetRounds`, `Battle.EnsureCanBeCastBy` con los rechazos `BattleNotPending`, `NotBattleParticipant` y `NotYourTurn`; después `Tournament.EnsureIsNotSuspended` con `TournamentSuspended`, y recién entonces el repertorio y `Cast`, que repite `EnsureCanBeCastBy` y valida el resto.
- [Fallar una batalla](diagramas/secuencia-fallar-batalla.png): `EnsureIsNotSuspended` con `TournamentSuspended` entre `EnsureOrganizedBy` y `Battle.Resolve`.

Las notas de los dos diagramas explican el orden. El [diagrama de estados del torneo](diagramas/estados-torneo.png) de OD2-109 sigue mostrando las transiciones hacia y desde Suspendido.

**Propuesto por IA.** A pedido de Juan Manuel Rodríguez, Codex y OpenCode (el modelo Big Pickle figura como coautor en los commits) propusieron el guard en `Tournament` y la excepción propia, mantuvieron las precedencias de participación/turno y autorización, y escribieron los ciclos TDD, los casos de Postman y la documentación. A pedido de Manuel, Claude (Claude Code) cerró el PR: integró `develop`, fijó `TournamentSuspendedException` en las aserciones, comentó por qué `Battle` expone `EnsureCanBeCastBy`, regeneró los dos diagramas de secuencia con la API de Astah y corrió Newman contra SQL Server. Se aceptó el nombre `TournamentSuspended` y el mensaje con el motivo. Se descartaron el guard en controllers y reutilizar `TournamentNotInProgress` para las batallas.

**Límite.** La pantalla que muestra y opera la suspensión es OD2-111.

## 2026-11-15 — Estilo visual y navegación del front

**Problema.** El front usaba Bootstrap sin tema y eso afectaba la UX:
- La barra superior, con hasta nueve ítems para el Administrador, se partía en dos líneas.
- Todos los estados del torneo salvo Suspendido se veían con el mismo gris.
- La alerta de errores quedaba fuera de vista al hacer scroll, aunque las pantallas remiten a ella ("el motivo aparece en la alerta de errores").
- El inicio estaba casi vacío para el anónimo, el Organizador y el Administrador.

**Alternativas.**
- Reescribir las plantillas con otra librería (Angular Material) o con componentes propios: cambia todas las pantallas a cuatro días de la entrega y choca con los PR abiertos.
- Compilar Bootstrap desde Sass con variables propias: suma una cadena de Sass para cambiar colores y tipografía.
- Una capa de tema en `styles.css` que pisa las variables CSS de Bootstrap 5.3 (elegida).

**Decisión y justificación.** Capa de tema, sin reescribir las pantallas:
- `styles.css` define la paleta (`--fo-ink`, `--fo-paper`, `--fo-aura`, `--fo-flare`) y pisa las variables de Bootstrap. Donde el CSS compilado trae el azul fijo (`.btn-primary`, `.btn-outline-primary`, foco de inputs, checks, pills, `.btn-close`) se pisan las variables o las reglas de cada componente.
- Tipografía Archivo (Google Fonts; sin conexión cae a la fuente del sistema): títulos condensados y pesados, cuerpo en ancho normal y números tabulares en las tablas.
- `MainLayoutComponent`: en escritorio, barra lateral con el menú agrupado (Competencia, Skills, Administración); en el celular, barra superior con un botón Menú manejado con una señal, porque no se carga el JS de Bootstrap. El botón tiene `aria-expanded` y el ítem activo `aria-current`. La alerta de errores queda fija arriba al hacer scroll.
- `TournamentStatusComponent`: un color por estado, además del nombre.
- Inicio: portada para el anónimo y accesos por rol. El indicador de turno del Jugador (OD2-130) se resalta en ámbar, con un contador y un punto que pulsa (sin animación si el sistema pide reducir movimiento).

**Conceptos del curso.** Separación de presentación y lógica: el cambio es CSS y plantillas, y servicios, guards e interceptores no cambian. El layout como componente contenedor de la navegación. Accesibilidad: foco visible, blanco sobre el color primario con contraste 5:1 (AA) y menú navegable con teclado.

**Evidencia.** `ng build` sin errores. Recorrido contra la API real como anónimo, Jugador, Organizador y Administrador, a 1024 px y a 375 px, sin enviar ningún cambio sobre los datos de prueba:
- el menú del celular abre y cierra, también al elegir un ítem y al salir, y la página no tiene scroll horizontal;
- cada estado tiene su color en el listado;
- la alerta de error queda fija arriba (404 de una batalla inexistente);
- el Organizador ve las acciones del torneo y el formulario de fallo con el color nuevo en los radios. De paso se separaron los botones Generar ronda y Finalizar torneo, que quedaban pegados.

El indicador de turno con batallas pendientes se verificó simulando en el navegador la respuesta de `GET /players/me/battles?myTurn=true`, porque ningún jugador de los datos de prueba tiene un turno pendiente.

**Revisión con las guías de interfaz de Apple (Human Interface Guidelines).** Antes del PR se midieron en el navegador, con un script, el tamaño de cada control y el contraste de cada texto de las diez pantallas del Administrador. Resultados y ajustes:
- *Tamaño táctil de 44 × 44 pt.* A 375 px los inputs y botones medían 38 px, los botones chicos 31 y los ítems del menú 39. En pantallas angostas o táctiles (`max-width: 991.98px` o `pointer: coarse`) pasan a 44 px como mínimo; con mouse se conserva la densidad de Bootstrap.
- *Contraste 4,5:1.* El rojo de Bootstrap daba 4,08:1 sobre el fondo gris («Cancelar torneo», mensajes de validación). Se oscureció a `#b42a37` (5,7:1).
- *Estilo destructivo solo para lo destructivo.* «Fallar batalla» usaba el botón rojo, pero registrar el veredicto no borra nada: pasa a ser la acción principal.
- *Consistencia.* El menú decía «Catálogo» y la pantalla «Skills»: el título pasa a «Catálogo de skills». El ámbar queda solo para el indicador de turno; en la barra oscura, el ítem activo y el botón Ingresar usan el turquesa claro.
- *Navegación con teclado.* Se agregó un botón «Saltar al contenido», que es lo primero que se enfoca. Escape cierra el menú del celular y devuelve el foco al botón Menú.
- *Error encontrado.* En escritorio con poca altura (1280 × 640) el menú del Administrador no hacía scroll y Salir quedaba fuera de la pantalla; se corrigió con `min-height: 0` en el cuerpo de la barra.

Al terminar, el script no encontró controles por debajo de 44 px a 375 px ni de 24 px en escritorio, ni textos por debajo de 4,5:1.

**Segunda vuelta: modo oscuro y otros estándares de UX.** A pedido de Manuel se sumó lo que había quedado afuera:
- *Modo oscuro que sigue al sistema.* Las guías piden respetar la apariencia elegida en el sistema y no agregar un ajuste propio de la app. Un script en `index.html` pone `data-bs-theme` según `prefers-color-scheme` antes de la primera pintura y lo actualiza si el sistema cambia. Así los componentes de Bootstrap pasan a su versión oscura, y `styles.css` redefine nuestros tokens bajo `[data-bs-theme='dark']`. El turquesa se separó en dos tokens: el relleno de los botones (con texto blanco) y el de textos y bordes. En oscuro el segundo se aclara, porque el mismo color no sirve para las dos cosas. Se agregó `color-scheme` para que los controles nativos (fechas, scroll) también salgan oscuros.
- *Radios y casillas de 44 pt.* En pantallas táctiles toda la fila es tocable: la etiqueta ocupa el ancho y la casilla es más grande. Los radios de Fallar batalla pasan a ir uno por fila.
- *Título de la pestaña por pantalla.* Cada ruta lleva `title`, igual que su `<h1>`, y `PageTitleStrategy` lo muestra como «Torneos | FarmeORT». Sirve para el historial, los marcadores y los lectores de pantalla.
- *Scroll al cambiar de pantalla.* Abrir un torneo desde el fondo del listado dejaba el detalle a esa altura; ahora cada navegación empieza arriba.
- *Detalles.* `scroll-padding` evita que la barra fija del celular tape el campo enfocado. Se agregó un favicon con la marca y `theme-color` para la barra del navegador en el celular. En el grupo Skills, «Importar skills» pasa a «Importar» (Manuel lo marcó como redundante).
- *Verde accesible.* En oscuro, el botón «Activar» de skills daba 3,77:1; se le dio un verde propio para cada modo.

El mismo script, en modo claro y en oscuro, a 375 px y en escritorio, con Administrador y Organizador, no encontró controles por debajo del mínimo ni textos por debajo de 4,5:1.

**Propuesto por IA.** Claude Code propuso e implementó la capa de tema, la paleta, la tipografía, la barra lateral, los colores de estado y los accesos del inicio. Se descartó reescribir las pantallas para no chocar con los PR abiertos.

## 2026-11-16 — Cuadro gráfico del torneo (OD2-129)

**Problema.** El Ob2 pide dibujar el cuadro eliminatorio del torneo, visible también para el anónimo. Tiene que mostrar los dos jugadores de cada batalla, resaltar al ganador de cada una y al campeón, y dejar las rondas que faltan como casilleros vacíos. Además, `EloPairingStrategy` empareja cada ronda de nuevo, el ELO más alto contra el más bajo, así que los ganadores de las batallas 1 y 2 no tienen por qué cruzarse en la ronda siguiente. Al probarlo apareció un error previo: el modelo del front declaraba `champion` en el detalle, pero `GET /tournaments/{id}` no lo devuelve (solo lo trae la respuesta del PATCH a Finished), así que la alerta "Torneo finalizado" nunca se mostraba.

**Alternativas.** Para el dibujo: (a) un árbol con líneas que unen cada batalla con las dos de la ronda anterior; (b) una columna por ronda, sin líneas. Para el campeón: (c) agregarlo al detalle en el backend, con TDD, especificación y un PR aparte; (d) derivarlo en el front de los datos que ya trae el detalle.

**Decisión y justificación.** Se eligieron (b) y (d).
- Con el reemparejamiento por ELO, las líneas de (a) indicarían cruces que no existen. Cada columna es una ronda, con sus batallas en el orden en que las devuelve la API, y una nota debajo del cuadro lo aclara. Las filas de la grilla tienen el mismo alto, así que cada ronda queda centrada entre las batallas de la anterior y conserva el aspecto de cuadro.
- Hay log2(cupo) columnas. Una ronda que todavía no se generó tiene cupo / 2^n casilleros "Por definir", o "Sin disputar" si el torneo está Cancelado. Al final va la columna Campeón.
- El campeón es la única inscripción que sigue Accepted en un torneo Finished: es la misma regla con la que `Tournament.Finish` fija `ChampionId`. La función `tournamentChampion` la usan el cuadro y la alerta del detalle, y se quitó `champion` del modelo porque la API no lo manda. Así el ticket usa solo `GET /tournaments/{id}`, como pide su checklist, sin cambiar el contrato.
- `TournamentBracketComponent` es un hijo presentacional: recibe el detalle con `input()` y no hace requests. La carga y el error los resuelve el padre. Si el torneo está Suspendido, reusa `TournamentStatusComponent` para mostrar el estado y el motivo arriba del cuadro.
- Con cupo 64 son 7 columnas: el cuadro se desplaza en horizontal dentro de una región con foco de teclado, y la página no se ensancha. El ganador se marca con color, negrita y un ✓, además de un texto "(ganador)" para lectores de pantalla, así que no depende solo del color. Los colores salen de variables de Bootstrap (`--bs-*`), y se verificó que el cuadro se lee bien con `data-bs-theme="dark"`, el atributo con el que OD2-156 activa el modo oscuro.
- Las batallas del cuadro no tienen enlace, porque `/battles` exige rol y al anónimo lo mandaría al login. Los enlaces siguen en la tabla de la última ronda.

**Conceptos del curso.** Componentes padre e hijo con `input` (el detalle es el contenedor y el cuadro el presentacional), propiedades derivadas con `computed`, reutilización de componentes (`TournamentStatusComponent`), y las reglas de negocio en el dominio: el front lee el campeón con la misma regla de `Tournament.Finish`, sin inventar una nueva.

**Evidencia.** `ng build` y Prettier sin errores, y la consola sin errores. Se probó contra la API local y SQL Server, con torneos creados solo con endpoints: cupo 4 Finalizado; cupo 8 En curso (ronda 2 con una batalla Pendiente), Suspendido con motivo y Cancelado; cupo 64 Abierto, En curso y Finalizado. Se probó como anónimo, como Administrador (el Cancelado), como Organizador dueño y como Jugador participante. Como Organizador se falló la última batalla de la ronda 2 y se generó la ronda 3 desde el detalle: el cuadro mostró la batalla nueva sin recargar la página, porque el padre vuelve a pedir el detalle con `(updated)="load()"` y el `computed` del hijo se recalcula con el nuevo `input`. Con 64 jugadores, las columnas tienen 32, 16, 8, 4, 2 y 1 batallas más el campeón, y quedan 63 ganadores marcados. A 375 px el cuadro se desplaza adentro y la página no desborda. Las capturas están en el PR.

**Propuesto por IA.** Claude (Claude Code) propuso no dibujar líneas por el reemparejamiento por ELO y derivar el campeón en el front, y escribió el componente, el arreglo y esta entrada. Se descartaron el árbol con líneas y el cambio de contrato en el backend.

## 2026-11-16 — ID del registro en Auditoría (OD2-159)

**Problema y decisión.** La tabla omitía el ID autogenerado del registro, aunque la API y el modelo Angular ya lo incluían. Se agrega como primera columna «ID del registro», con `scope="col"` y el valor `entry.id`, separado de «ID de la entidad». Se usa la identidad persistida; un contador de filas no permitiría identificar el registro real. Se conservan filtros, orden, fechas con offset, permisos, estados y contenedor responsive.

**Evidencia e IA.** Codex (GPT-6) asistió en la modificación mínima de la plantilla y la verificación. Se siguió la decisión indicada por JMC, sin ampliar el contrato ni el backend. Build de producción y formato de la plantilla correctos; recorrido como Administrador contra API real y SQL Server QA: Skill 1 muestra registro 13; Torneo 3 muestra 11, 10 y 9, coincidentes con el GET. Se verificaron vacío y desplazamiento horizontal a 390 px. Conceptos: identidad persistente y separación entre presentación y contrato.

## 2026-11-17 — El anónimo sigue consultando el catálogo de skills (respuesta del foro, OD2-89)

**Problema.** El 17/11 el foro respondió cómo resolver el filtro por skill obligatoria del listado de torneos (1.3) para el anónimo, que no ve el catálogo. Según la respuesta, se puede habilitar una consulta pública de solo lectura con lo mínimo para armar el selector: id, código y nombre. La consulta completa con filtros de 2.2 sigue siendo de los roles con sesión: el Administrador y, según el foro del Ob1 (07/09 y 10/09), también el Organizador y el Jugador. Nosotros ya teníamos `GET /skills` y `GET /skills/{id}` públicos desde el Ob1 (especificación, sección del recurso `/skills`), así que el anónimo recibe la representación completa y puede usar los filtros.

**Alternativas.** (a) Restringir `GET /skills` a usuarios con sesión y agregar un endpoint público mínimo, por ejemplo con `id`, `code` y `name`, para el selector. (b) Mantener la consulta pública como está y justificarla.

**Decisión y justificación.** Se eligió (b).
- La respuesta del foro permite habilitar la consulta pública ("pueden habilitar"); no obliga a quitar la que ya existe. La gestión (alta, modificación y cambio de estado) sigue siendo exclusiva del Administrador, con `[AuthenticationFilter]` y `[AuthorizationFilter(Role.Administrator)]`.
- El catálogo no tiene datos sensibles ni datos de usuarios: código, nombre, descripción, categoría, dificultad y si está activa. El detalle público de un torneo (`GET /tournaments/{id}`) ya devuelve las skills obligatorias con esa misma representación completa, así que un endpoint mínimo no ocultaría nada que el anónimo no vea ya.
- (a) implicaba, a dos días de la entrega, cambiar un contrato del Ob1 que usan el selector del listado, el repertorio (1.4) y las obligatorias (2.4), con TDD, especificación, front y Postman, y el riesgo de romper pantallas que ya funcionan. El beneficio era solo de alcance, no de seguridad.
- El selector del listado de torneos ya funciona para el anónimo con `GET /skills` sin token, incluidas las skills inactivas que pueden estar en torneos históricos.

**Conceptos del curso.** Autorización por rol con filtros de acción, diseño del contrato REST (un recurso con una representación, no un endpoint por consumidor) y estabilidad del contrato publicado.

**Evidencia.** `SkillsController`: los `GET` no llevan filtros de autenticación, y los `POST`, `PUT` y `PATCH` sí. La especificación ya documenta los roles Anónimo, Jugador, Organizador y Administrador para los dos `GET`. El listado de torneos (`tournament-list.component.ts`, `loadSkills`) arma el selector con esa consulta. Respuesta del foro registrada en las aclaraciones del Ob2 del equipo.

**Propuesto por IA.** Claude (Claude Code) leyó la respuesta del foro, detectó la diferencia con el contrato actual y planteó las dos alternativas. El equipo (Manuel) eligió mantener la consulta pública. Claude escribió esta entrada.

## 2026-11-17 — Diagramas legibles a tamaño de página en el PDF (OD2-131)

**Problema.** La devolución del Obligatorio 1 (10/11) marcó dos mejoras: la vista física y de componentes estaba incompleta, y los diagramas no se leían a tamaño de página. Al medir el PDF del Obligatorio 2, el texto de los diagramas quedaba entre 1,2 y 3,1 puntos, porque cada diagrama completo se achicaba al ancho de una página A4, y el diagrama de componentes dibujaba 5 de los 11 assemblies. El PDF tiene 30 páginas como máximo.

**Alternativas.** (a) Dejar los diagramas completos, que son vectoriales y se leen con zoom. (b) Pasar todos los diagramas a páginas A3 sin cambiarlos: no alcanza, porque para quedar legibles necesitan más páginas de las que hay. (c) Reducir lo que muestra cada diagrama del PDF y además usar A3, que el Documento 302 admite para diagramas complejos.

**Decisión y justificación.** Se eligió (c), sin perder información en el repositorio.
- Los diagramas de clases muestran cada operación con los nombres de sus parámetros y sin los tipos, y sus cajas se reacomodaron sin espacio vacío. No cambia el modelo, solo la presentación.
- Las secuencias del PDF son versiones resumidas (`secuencia-*-resumen`): el camino principal con menos líneas de vida, y los rechazos listados en la nota. Las completas, con un `break` por rechazo, siguen en `docs/diagramas` con el mismo nombre.
- El diagrama de componentes se rehízo con los once assemblies, la SPA y la base, y con las referencias directas de cada `.csproj` como dependencias. El de despliegue ya existía desde el 16/11.
- El texto va en A4 y los diagramas, a continuación de cada capítulo, en diez páginas A3 con dos diagramas cada una. El diagrama de clases de la auditoría quedó fuera del PDF, porque sus clases ya están en los de extensión y DataAccess; sigue en `docs/diagramas`.
- Resultado medido sobre el PDF: el texto de los diagramas queda entre 3,7 y 5,0 puntos (promedio 4,3) y el documento sigue en 30 páginas más el anexo.

**Conceptos del curso.** Modelo 4+1 (vista de desarrollo y vista física), diagramas de interacción de alto nivel frente a diagramas de detalle, notación UML de componentes.

**Evidencia.** `docs/documentacion-ob2.md` (directivas de página A3), `docs/diagramas/diagrama-componentes.*`, `diagramas-de-clases.asta`, `Modelo de Dominio FarmeORT.*` y los cinco `secuencia-*-resumen.*`. Los generadores (`Compact.java`, `SeqResumen.java`, `ComponentsOb2.java`) y el del PDF están fuera del repositorio, con el resto de las herramientas de documentación.

**Propuesto por IA.** Claude (Claude Code) midió el tamaño del texto de cada diagrama en el PDF, planteó las tres alternativas y, con la decisión de Manuel de rehacerlos, escribió los generadores y esta entrada. Juan Manuel Rodríguez revisó y aprobó el PR #99 el 17/11; sus tres observaciones (nombrar la vista de escenarios, cerrar esta frase y aclarar por qué el total de cobertura del anexo difiere del resumen del bot) se aplicaron en el mismo PR.
