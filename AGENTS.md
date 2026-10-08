# AGENTS.md

Guía para los agentes de código (Codex, Claude Code, etc.) que trabajan en este repositorio. Mismo contenido que `CLAUDE.md`.

## Contexto

Obligatorio 1 de DA2 (ORT) — **FarmeORT: Batallas de Aura**, una Web API REST en .NET 10. Entrega: **jueves 08/Oct/2026 21:00**, con release mergeado a `main` en `IngSoft-DA2/255503-302873-308985` + zip de 4 PDFs en Gestión. Merge a `main` fuera de hora = −50 % de la nota.

Código en inglés; documentos, commits y PRs en español salvo indicación contraria.

### Equipo y reparto

| Quién | Rebanada | Funcionalidades | Clase que arranca |
|---|---|---|---|
| Ciapessoni (A) | Usuarios y auth | 1.2 registro, 1.1 login/logout + filtros, 1.4 repertorio, 2.1 usuarios, 2.6 ranking | `User` |
| Rodríguez (B) | Torneos e inscripciones | 2.3 torneos, 2.4 skills obligatorias, 1.3 consulta, 1.5 inscripción `*`, 1.6 consulta de inscripciones | `Tournament` |
| Manuel (C, usuario de esta sesión, GitHub `manuelgcn`) | Skills y batallas | 2.2 catálogo `*`, 1.10 ELO, 2.5 rondas `*`, 1.8 lanzar `*`, 1.9 fallar `*`, 1.7 batallas | `Skill` |

Cada clase del dominio tiene un dueño; para cambiar una ajena se le avisa. Las historias están en Jira (`https://manuelgarciaconde.atlassian.net`, proyecto `OD2`, p. ej. OD2-23 = 2.3 Torneos), con criterios de aceptación y DoD: antes de dar una historia por terminada, contrastarla con su ticket.

### Layout del workspace

```
Obligatorio DA2/
├── 255503-302873-308985/                      repo git (org IngSoft-DA2), rama por defecto develop
├── 255503-302873-308985-self-hosted-runner/   runner Docker, FUERA del repo, NUNCA se commitea
├── ObligatorioDA2_2026.2_1.pdf                letra oficial (fuente de verdad de los requisitos)
├── aclaraciones-foro-letra.md                 respuestas del foro docente por funcionalidad (modifican la letra)
├── Plan obligatorio DA2.md                    cronograma, reglas de la letra resumidas, rúbrica
├── guia-equipo-farmeort.md                    reparto, flujo por historia y DoD del equipo
├── documentacion-fuera-del-repo/plans/        planes por historia (01 setup, 02 OD2-23 torneos, …)
├── github-self-hosted-runner-docker.md        Dockerfile/compose/entrypoint de la cátedra (ya con .NET 10)
├── Deploy Ob1.pdf                             instrucciones de deploy de la cátedra
└── token github.txt                           PAT (usuario GitHub: manuelgcn) — no commitear
```

La documentación de la entrega vive en el repo, en `docs/`, como Markdown: `bitacora-de-diseno.md`, `especificacion-api.md` (documento 2, evidencia del diseño y especificación de la API) y `diagramas/` (modelo de dominio y diagramas de secuencia en Astah, `.asta`, cada uno con su exportación `.png`; se editan solo en Astah). Fuera del repo quedan la letra, las notas internas del equipo y los planes. `AGENTS.md` (en el repo) tiene las mismas reglas que este archivo para otros agentes: si se cambia una regla acá, se actualiza allá.

## Comandos

### .NET (desde la raíz de la solución)

```bash
dotnet restore FarmeORT.slnx
dotnet build FarmeORT.slnx -c Release
dotnet test FarmeORT.slnx --settings .runsettings --collect:"XPlat Code Coverage"
dotnet format FarmeORT.slnx --verify-no-changes   # lo que corre el check Analysis
dotnet format FarmeORT.slnx                        # obligatorio antes de cada push
```

Un solo proyecto / un solo test:

```bash
dotnet test tests/FarmeORT.Domain.Tests --settings .runsettings
dotnet test tests/FarmeORT.BusinessLogic.Tests --filter "FullyQualifiedName~TournamentServiceTests"
dotnet test tests/FarmeORT.Domain.Tests --filter "Name=CodeShorterThanFiveCharsThrows"
```

Esos comandos son exactamente lo que ejecuta el runner: si pasan localmente, el PR pasa.

### API local y Postman

```bash
dotnet run --project src/FarmeORT.WebApi --launch-profile http        # http://localhost:5193
npx --yes newman run "Datos/postman/FarmeORT API.postman_collection.json" -e Datos/postman/FarmeORT.postman_environment.json --folder tournaments
```

Usuarios y sesiones ya se guardan con EF Core, así que la API necesita la base migrada (`dotnet ef database update`, ver abajo) antes de arrancar. Al arrancar, `AdministratorBootstrap` siembra, si no existen, `admin@farmeort.local` / `AdminPassword#123` (Administrador) y `organizador@farmeort.local` / `OrganizerPassword#123` (Organizador). Cada carpeta de la colección se corre completa y en orden (prepara sus datos y guarda ids en variables); se puede repetir sin reiniciar la API porque genera códigos y emails aleatorios.

### Base de datos (EF Core Code First)

```bash
dotnet ef database update --project src/FarmeORT.DataAccess --startup-project src/FarmeORT.WebApi
dotnet ef migrations add <Nombre> --project src/FarmeORT.DataAccess --startup-project src/FarmeORT.WebApi
```

`FarmeORTContext` vive en `FarmeORT.DataAccess` y las migraciones en `src/FarmeORT.DataAccess/Migrations/` (excluidas de la cobertura). La connection string `FarmeORT` de `appsettings.json` apunta a `.\SQLEXPRESS`; quien use otra instancia la sobrescribe sin tocar el archivo con la variable de entorno `ConnectionStrings__FarmeORT` (p. ej. `Server=(localdb)\MSSQLLocalDB;Database=FarmeORT;Trusted_Connection=True;TrustServerCertificate=True`). Enums como texto, ids `int` identity, `Session` con el token como clave. Los tests del contexto usan Sqlite en memoria.

### Runner self-hosted

```bash
cd "255503-302873-308985-self-hosted-runner"
docker compose up --build -d
docker logs -f da2-self-hosted-runner    # debe terminar en "Listening for Jobs"
docker exec -it da2-self-hosted-runner dotnet --version   # debe ser 10.x
```

Requiere Docker Desktop corriendo (`docker info` falla con `npipe:////./pipe/dockerDesktopLinuxEngine` si no lo está). Los runners son un **pool compartido del equipo**: si ninguno está online, todos los PRs quedan en "pending"/"Waiting for a runner". Si se regenera el PAT, actualizar `.env` y reiniciar el contenedor.

## Arquitectura

Un assembly por paquete lógico (lo exige el ítem "Independencia de librerías" de la letra). Solución en la raíz, proyectos en `src/` y `tests/`:

| Proyecto | Responsabilidad |
|---|---|
| `FarmeORT.WebApi` | Controllers, filtros (auth y excepciones), `Bootstrap/`, `Program.cs`, registro de DI |
| `FarmeORT.Domain` | Entidades y reglas puras (`User`, `Session`, `Skill`, `PlayerSkill`, `Tournament`, `Registration`, `Round`, `Battle`, `BattleParticipant`, `BattleTurn`) y enums |
| `FarmeORT.IBusinessLogic` / `FarmeORT.BusinessLogic` | Interfaces de servicios / casos de uso + ELO |
| `FarmeORT.IDataAccess` / `FarmeORT.DataAccess` | Interfaces de repositorios / repositorios EF Core (Scoped); los en memoria quedan para los tests de integración |
| `FarmeORT.Models` | DTOs de request/response con `ToEntity()` / `FromEntity()` |
| `FarmeORT.Exceptions` | Excepciones de dominio, mapeadas a códigos HTTP en el filtro global |

**Dirección de dependencias** (invariante que no se rompe): la WebApi conoce las *interfaces*; las implementaciones conocen el dominio; nadie referencia a la WebApi. `WebApi` referencia `BusinessLogic` y `DataAccess` **únicamente** para registrarlos en DI — los controllers solo tipan contra `IBusinessLogic`.

Reglas de diseño que la rúbrica mira explícitamente:

- **Todo se inyecta por interfaz.** Servicios y repositorios se resuelven por `IXxx` en `Program.cs`.
- **Sin `try/catch` en controllers.** Las excepciones de dominio suben y un único `ExceptionFilter` las traduce a status + cuerpo de error.
- **`IEloCalculator` es punto de extensión obligatorio:** el servicio que finaliza la batalla lo recibe inyectado; una regla de ELO nueva = clase nueva + registro en DI, sin tocar el código de finalización.
- Controllers: `[Route("api/v1/recurso")]` en minúscula y plural (sin `[controller]`), clase `sealed`, sin lógica de negocio; escrituras con `[AuthenticationFilter]` + `[AuthorizationFilter(Role.X)]`.

### Convenciones de código (seguir lo hecho en `Skill`, `SkillService`, `SkillsController`)

- **Dominio:** clases `sealed`; validación en los setters con `ValidationException`; límites como constantes (`MinimumCodeLength`…); textos recortados con `TrimmedWithLengthBetween` antes de validar el largo; campos privados sin `_` (`code`, `name`), inicializados (`= string.Empty`, `= []`). Reglas que relacionan dos atributos van en un método que los recibe juntos (`Tournament.SetDates(start, end)`); transiciones de estado como métodos de la entidad (`EnsureIsOpen()`, `Cancel()`).
- **Servicios:** `sealed` con constructor primario; `GetById` lanza `XxxNotFoundException`; `EnsureXxx` privados para cada regla; al modificar, lo que puede fallar contra el estado guardado va primero para no dejar la entidad a medias.
- **DTOs:** records con propiedades nullable; los faltantes llegan al dominio para que rechace con su mensaje, salvo los que el dominio no puede distinguir (fechas, ids) que el DTO rechaza con 400.
- **Excepciones:** una clase de tres líneas por motivo que hereda de la base de su código (`ValidationException` 400, `UnauthorizedException` 401, `ForbiddenException` 403, `NotFoundException` 404, `BusinessRuleException` 409). El código `error` del cuerpo es el nombre de la clase sin `Exception` (`TournamentNotOpen`).
- **Tests:** MSTest, nombres en inglés que describen la regla (`CapacityAboveSixtyFourThrows`), Moq en `BusinessLogic.Tests` y `WebApi.Tests`, tests de integración con `WebApplicationFactory<Program>` para auth y flujo completo. Todos los proyectos de test necesitan `coverlet.collector`.

## Contrato de la API

- Base `/api/v1`. Recursos en plural y minúscula, JSON `camelCase`, enums como texto, fechas ISO 8601 (`DateOnly` para fechas sin hora, p. ej. torneos).
- Acciones no-CRUD como sub-recursos: `POST /battles/{id}/turns`, `POST /battles/{id}/verdict`, `POST /tournaments/{id}/rounds`.
- **Cambios de estado con `PATCH`** sobre el recurso, nunca `DELETE` ni endpoints de acción: skills `{ "isActive": bool }`, torneos `{ "status": "Cancelled" }` (2.5 agrega `Finished`), inscripciones `{ "status": "Cancelled" }` (1.5: `POST /tournaments/{id}/registrations` y `PATCH /tournaments/{id}/registrations/{registrationId}`, solo rol Jugador y solo la propia). Decisiones en la bitácora (2026-09-17, 2026-10-03 y 2026-10-04).
- Auth: token opaco emitido en `POST /sessions`, enviado como `Authorization: <token>` (sin `Bearer`); 401 sin token / token inválido, 403 por rol insuficiente o recurso ajeno.
- **Frontera 400 vs 409** (decisión ya tomada, mantenerla consistente): 400 = request mal formado o violación de una regla del atributo en sí; 409 = request bien formado que choca con el estado del sistema (cupo lleno, ya inscripto, torneo no Abierto, no es tu turno, skill inactiva, duplicados, organizador sin rol).
- Cuerpo de error único en toda la API: `{ "status", "error", "message", "details" }`. La letra exige "rechazada, indicando el motivo" en 1.5, 1.8, 1.9, 2.4 y 2.5.

Implementado en `develop` o en PR: `sessions`, `players` (registro), `skills` (2.2) y `tournaments` (2.3, PR #9: `POST`, `PUT`, `PATCH`; 1.3: `GET` con filtros `status`, `from`, `to`, `name`, `mandatorySkillId` y `GET /{id}` con el detalle completo, ambos públicos con `[AuthenticationFilter(optional: true)]`: el anónimo no ve Cancelados, un token inválido da 401, `Cache-Control: no-store`) y `tournaments/{id}/mandatory-skills` (2.4: `PUT` del Organizador dueño del torneo con `{ "skillIds": [...] }`, `GET` público), `players/me/skills` (1.4), `tournaments/{id}/registrations` (1.5), `tournaments/{id}/rounds` (2.5), `battles/{id}/turns` (1.8: `POST` del Jugador participante con `{ "skillId": int }`; las reglas viven en `Battle.Cast`) y `battles/{id}/verdict` (1.9: `POST` del Organizador del torneo con `{ "winnerId": int, "comment": string }`; las reglas viven en `Battle.Resolve`, que recibe `IEloCalculator.Calculate` como función; ganadas y perdidas no se guardan, se derivan del ganador de cada batalla Finished). El contrato completo está en `docs/especificacion-api.md`, sección 3.

## CI y flujo de trabajo

Dos workflows en `.github/workflows/` que reusan los de la cátedra (`IngSoft-DA2/workflows@self-hosted`, `runs-on: self-hosted`) con `solution-name: FarmeORT.slnx`:

- **`build-test.yml`** → checks **Run / Build** y **Run / Test** (`dotnet test` con cobertura XPlat y ReportGenerator; comenta el PR con la tabla de cobertura, que va al PDF de TDD).
- **`code-analysis.yml`** → check **Run / Analysis** (`dotnet format --verify-no-changes`).

GitFlow: las ramas de historia salen de `develop` y vuelven por PR; `release/1.0` → `main` solo el día de la entrega. `main` y `develop` protegidas: PR obligatorio, Build/Test/Analysis en verde, 1 approval de otro integrante, sin bypass. Nunca commitear directo a `develop` ni `main`, y nadie mergea su propio PR sin review. Merge con merge commit (no squash).

### Commits y TDD

- Mensajes en español con prefijo: `test:`, `feat:`, `fix:`, `refactor:`, `chore:`, `docs:`. En los ciclos TDD, el título termina en `[red]` o `[green]` (`test: un torneo Finalizado no se puede cancelar [red]`). Los tests de cobertura que ya pasan van como `test:` sin sufijo.
- **Un solo test por commit rojo**, nunca varios juntos; el verde implementa lo mínimo; el refactor va en commit aparte con todo en verde.
- Funcionalidades `*` de la letra — **1.5 Inscripción, 1.8 Lanzar skill, 1.9 Fallar batalla, 2.2 Catálogo de skills, 2.5 Generar rondas/finalizar torneo** — exigen esa evidencia en el historial, sin aplastar, y cobertura 90–100 %. El resto se hace igual por consistencia.
- Sin línea `Claude-Session` en los commits; solo el trailer `Co-Authored-By`.

### Bitácora, Postman y documentos

Cada decisión de diseño con impacto se registra el mismo día en `docs/bitacora-de-diseno.md` (problema / alternativas / decisión y justificación / conceptos del curso / evidencia), marcando si la propuso una IA y qué se aceptó o rechazó. Este archivo y `CLAUDE.md` cuentan como evidencia de uso de IA en la entrega.

La colección Postman (`FarmeORT API` + environment con `baseUrl`, `token`, `adminToken`, `organizerToken`, `playerToken`) se actualiza en el mismo PR que agrega endpoints, con el camino feliz y cada rechazo, se exporta a `Datos/postman/` y se verifica con newman antes de commitear.

**Documentos de `docs/`:** se actualizan en el mismo PR que el cambio que documentan (una historia nueva suma su entrada de bitácora y su sección de la especificación), igual que Postman. Los marcadores `[COMPLETAR …]` y `[PENDIENTE …]` señalan lo que falta y no pueden quedar en la entrega. Los documentos finales (PDF con portada, índice y formato de la cátedra) se arman a partir de estos Markdown recién al cierre; las versiones que hay en Google Drive (cuenta `manu10.garciaconde@gmail.com`) quedaron congeladas al 2026-10-04 y no se actualizan más.

Nota de entorno: el `python` del PATH es el de Microsoft Store y no puede leer `AppData\Roaming`; para usar scripts de skills, copiarlos antes al scratchpad.
