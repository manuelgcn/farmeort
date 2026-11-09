# AGENTS.md

Guía para los agentes de código (Codex, Claude Code, etc.) que trabajan en este repositorio. Mismo contenido que `CLAUDE.md`.

## Contexto

Obligatorio 2 de DA2 (ORT) — **FarmeORT: Batallas de Aura**. Es la Web API REST en .NET 10 del Ob1 más una SPA Angular con todas las funcionalidades del Ob1 y del Ob2.

**Entrega: jueves 19/Nov/2026 21:00.** Ese día se hace el merge del release a `main` en `IngSoft-DA2/255503-302873-308985` y se sube a Gestión un zip con **un solo PDF**: hasta 30 páginas, más un anexo con los cambios de la API y el informe de cobertura. Un merge a `main` fuera de hora resta el 50 % de la nota. La defensa es obligatoria y eliminatoria, y cada integrante tiene que poder explicar toda la solución.

Lo nuevo del Ob2:
- reglas de ELO con factor K;
- importación de skills por plugins cargados por reflection;
- torneo Suspendido;
- auditoría de skills y torneos;
- cuadro gráfico del torneo;
- indicador de turno.

Código en inglés; documentos, commits y PRs en español salvo indicación contraria.

### Equipo y reparto

El reparto del Ob2 está en `documentacion-fuera-del-repo/plans/04-ob2-plan.md` §5 y en Jira: **asignado = quien escribe el código**.

Cada ticket tiene un **2.º dueño**, que revisa el PR y tiene que poder explicar ese código en la defensa:
- los tickets de Manuel los revisa Ciapessoni;
- los de Ciapessoni los revisa Manuel;
- los de Rodríguez los revisan Manuel y Ciapessoni, alternando.

Si un PR toca una clase ajena, revisa además el dueño de esa clase:
- `User`: Ciapessoni;
- `Tournament` y `Registration`: Rodríguez;
- `Skill` y las batallas: Manuel (GitHub `manuelgcn`, usuario de esta sesión).

Los tickets están en Jira (`https://manuelgarciaconde.atlassian.net`, proyecto `OD2`). Los del Ob2 tienen la etiqueta `ob2` y su checklist en la descripción, sin subtareas. Antes de dar un ticket por terminado, contrastarlo con su checklist y su DoD.

### Layout del workspace

```
Obligatorio DA2/
├── 255503-302873-308985/                      repo git (org IngSoft-DA2), rama por defecto develop
├── 255503-302873-308985-self-hosted-runner/   runner Docker, FUERA del repo, NUNCA se commitea
├── ObligatorioDA2_2026.2_2.pdf                letra del Ob2 (fuente de verdad; amplía la del Ob1)
├── ObligatorioDA2_2026.2_1.pdf                letra del Ob1 (sigue vigente)
├── aclaraciones-foro-ob2.md                   respuestas del foro del Ob2 y supuestos mientras no respondan
├── aclaraciones-foro-letra.md                 respuestas del foro del Ob1 (siguen siendo parte de la letra)
├── documentacion-fuera-del-repo/plans/        planes; 04-ob2-plan.md = plan, reparto, DoD y cronograma del Ob2
├── Guía de despliegue en IIS - OB2.pdf        instrucciones de deploy de la cátedra
├── 302fi.pdf                                  Documento 302 (formato del PDF)
└── token github.txt                           PAT (usuario GitHub: manuelgcn) — no commitear
```

La documentación de la entrega vive en el repo, en `docs/`, como Markdown: `bitacora-de-diseno.md`, `especificacion-api.md` (va al anexo del PDF) y `diagramas/` (modelo de dominio y diagramas de secuencia en Astah, `.asta`, cada uno con su exportación `.png`; se editan solo en Astah). Fuera del repo quedan la letra, las notas internas del equipo y los planes. `AGENTS.md` (en el repo) tiene las mismas reglas que este archivo para otros agentes: si se cambia una regla acá, se actualiza allá.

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

Los importadores llegan a `Plugins/` porque **su** build copia cada dll a `src/FarmeORT.WebApi/bin/<Configuración>/net10.0/Plugins/`; `dotnet run` de la WebApi sola no los compila, así que antes hay que compilar la solución en la misma configuración. El publish de la WebApi copia esa carpeta. Archivos de ejemplo en `Datos/importacion/`; la carpeta `skill-importers` de Postman hace la importación completa si se le pasa `--env-var importSourcePath=<ruta absoluta de skills.json>`.

### Frontend Angular (desde `frontend/`)

El front vive en `frontend/`, en la raíz del repo y **fuera de `FarmeORT.slnx`**, para que `dotnet format` no lo recorra (decisión D10). La carpeta la crea OD2-117, el proyecto base.

```bash
npm ci
npx ng serve      # http://localhost:4200, contra la API de environment.ts
npx ng build      # obligatorio antes de cada push: el CI de la cátedra no compila el front
```

`node_modules/`, `.angular/` y `frontend/dist/` no se commitean. Las URLs de la API van solo en `environment.ts`.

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
| `FarmeORT.SkillImporters.Abstractions` / `.Json` / `.Xml` | Contrato de los importadores de skills, sin referencias a la solución / importadores JSON y XML, plugins que la WebApi **no** referencia: se cargan por reflection desde `Plugins/` |
| `frontend/` (fuera de la `.slnx`) | SPA Angular; habla con la API solo por HTTP, con el token en `Authorization` |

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

- **`build-test.yml`** → checks **Run / Build** y **Run / Test** (`dotnet test` con cobertura XPlat y ReportGenerator; comenta el PR con la tabla de cobertura, que va al informe de cobertura del anexo).
- **`code-analysis.yml`** → check **Run / Analysis** (`dotnet format --verify-no-changes`).

GitFlow:
- Cada ticket sale de `develop` en una rama **`feature/OD2-XX-slug`** (los errores, `fix/OD2-XX-slug`) y vuelve por un PR titulado **`OD2-XX: …`**, con la plantilla de `.github/pull_request_template.md`.
- El backend (TDD) y el front de una funcionalidad van en PRs separados. Como referencia, hasta unas 400 líneas productivas por PR.
- `release/2.0` → `main` solo el día de la entrega, con tag `v2.0` y back-merge a `develop`.
- `main` y `develop` están protegidas: PR obligatorio, Build/Test/Analysis en verde, 1 approval del 2.º dueño y sin bypass.
- Nunca se commitea directo a `develop` ni a `main`, y nadie mergea su propio PR sin review. La review deja al menos un **comentario técnico** (la letra lo evalúa por integrante).
- Merge con merge commit (no squash) y la rama se borra.

**Jira:** Tareas por hacer → **En curso** (al crear la rama) → **En revisión** (al abrir el PR) → **Finalizada** (al mergear). Cada integrante tiene como máximo 2 tickets En curso.

**Reglas anti-bloqueo** (acordadas en el kickoff):
1. Un ticket En curso tiene un **PR en draft con commits dentro de las 48 h** de su fecha de inicio. La fecha de inicio es el vencimiento menos 2 días (S), 4 (M) o 6 (L).
2. Si a 2 días del vencimiento no hay PR en draft, el ticket **se reasigna sin discusión** en el siguiente control. Lo commiteado se conserva y el asignado pasa a ser quien lo termina.
3. Control de mitad de semana, los miércoles (10 min por chat), y checkpoint los domingos.
4. El front no espera al back: si el endpoint no está mergeado, la pantalla se hace contra el contrato de `docs/especificacion-api.md` con datos de ejemplo.
5. Las reviews no esperan: si el revisor no revisó en 24 h, revisa el otro integrante.
6. Cada endpoint nuevo se escribe primero en `docs/especificacion-api.md`, en un PR chico, y después se implementa.

**Migraciones:** una por PR. Si chocan en el `ModelSnapshot`, se rebasea sobre `develop` y se regenera. Las cinco del Ob2 se mergean en este orden:
1. E1-1, token de concurrencia en `Tournament`;
2. E2-1, `EloRules`;
3. E5-1, `AuditLogs`;
4. E4-1, motivo de suspensión;
5. E2-2, FK de la regla en `Tournament`.

Nadie espera a una migración atrasada: se mergean las que están listas y la atrasada se regenera después.

### Commits y TDD

- Mensajes en español con prefijo: `test:`, `feat:`, `fix:`, `refactor:`, `chore:`, `docs:`. En los ciclos TDD, el título termina en `[red]` o `[green]` (`test: un torneo Finalizado no se puede cancelar [red]`). Los tests de cobertura que ya pasan van como `test:` sin sufijo.
- **Un solo test por commit rojo**, nunca varios juntos; el verde implementa lo mínimo; el refactor va en commit aparte con todo en verde.
- **TDD solo en el backend y la API**; el front no lleva TDD y se verifica con `ng build` y recorriendo la pantalla contra la API real.
- Todo el backend nuevo del Ob2 se hace con el rigor de las funcionalidades `*`: evidencia en el historial, sin aplastar, y cobertura de al menos 90 % en las clases nuevas. Las funcionalidades `*` del Ob1 son **1.5 Inscripción, 1.8 Lanzar skill, 1.9 Fallar batalla, 2.2 Catálogo de skills y 2.5 Generar rondas/finalizar torneo**.
- Un error tiene primero su test rojo que lo reproduce y después el arreglo, y borra su línea de "Errores conocidos" del README.
- Sin línea `Claude-Session` en los commits; solo el trailer `Co-Authored-By`.

### Definition of Done

Los DoD backend y frontend completos están en la plantilla de PR (`.github/pull_request_template.md`) y en cada ticket. Lo que más se olvida:
- **Backend:** el mismo PR incluye la sección de la especificación, la entrada de la bitácora si hubo una decisión, el diagrama de secuencia si la funcionalidad es relevante, los requests de Postman verificados con newman y la migración.
- **Front:** la pantalla funciona contra la API real con cada rol, muestra `message` y `details` de los rechazos, tiene estados de carga, vacío y error, y el PR lleva una captura.

### Bitácora, Postman y documentos

Cada decisión de diseño con impacto se registra el mismo día en `docs/bitacora-de-diseno.md` (problema / alternativas / decisión y justificación / conceptos del curso / evidencia), marcando si la propuso una IA y qué se aceptó o rechazó. Este archivo y `CLAUDE.md` cuentan como evidencia de uso de IA en la entrega.

En el Ob2, Postman **ya no es un entregable**: el video se graba desde el front. Igual se mantiene como regresión de la API. La colección `FarmeORT API` y su environment (`baseUrl`, `token`, `adminToken`, `organizerToken`, `playerToken`):
- se actualizan en el mismo PR que agrega endpoints, con el camino feliz y cada rechazo;
- se exportan a `Datos/postman/`;
- se verifican con newman antes de commitear.

**Video:** hasta 15 minutos, desde el front Angular, con todas las funcionalidades del Ob1 y del Ob2 y los casos elaborados de las `*`. El supuesto vigente está en `aclaraciones-foro-ob2.md`.

**Documentos de `docs/`:**
- Se actualizan en el mismo PR que el cambio que documentan, igual que Postman. Una historia nueva suma su entrada de bitácora y su sección de la especificación.
- Los marcadores `[COMPLETAR …]` y `[PENDIENTE …]` señalan lo que falta y no pueden quedar en la entrega.
- El PDF único se arma a partir de estos Markdown, con el formato del Documento 302 y organizado según 4+1. Repite el diseño del Ob1 actualizado y suma métricas (H, A, I, D), extensibilidad, las 4 mejoras de diseño, las decisiones del front y el uso de IA.

Nota de entorno: el `python` del PATH es el de Microsoft Store y no puede leer `AppData\Roaming`; para usar scripts de skills, copiarlos antes al scratchpad.
