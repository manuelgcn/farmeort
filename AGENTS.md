# AGENTS.md

Guía para los agentes de código (Codex, Claude Code, etc.) que trabajan en este repositorio. Mismo contenido que `CLAUDE.md`.

## Contexto

Obligatorio 1 de DA2 (ORT) — **FarmeORT: Batallas de Aura**, una Web API REST en .NET 10. Entrega: **jueves 08/Oct/2026 21:00**, con release mergeado a `main` en `IngSoft-DA2/255503-302873-308985` + zip de 4 PDFs en Gestión. Merge a `main` fuera de hora = −50 % de la nota.

La documentación del proyecto está en español; escribir código en inglés y documentos/commits/PRs en español salvo indicación contraria.

### Layout del workspace

```
Obligatorio DA2/
├── 255503-302873-308985/                      repo git (org IngSoft-DA2), rama por defecto develop
├── 255503-302873-308985-self-hosted-runner/   runner Docker, FUERA del repo, NUNCA se commitea
├── Guia 1 - Repositorio y GitHub Actions.md   pasos 0–8: repo, runner, workflows, esqueleto, PRs
├── Guia 2 - Documento de especificacion...md  contrato HTTP: REST, auth, códigos, recursos
├── Plan obligatorio DA2.md                    cronograma semana 0–4, reparto, rúbrica
├── github-self-hosted-runner-docker.md        Dockerfile/compose/entrypoint de la cátedra (ya con .NET 10)
└── token github.txt                           PAT (usuario GitHub: manuelgcn) — no commitear
```

Antes de trabajar en una tarea, leer la guía correspondiente: son la fuente de verdad y la rúbrica se corrige contra ellas.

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
dotnet test tests/FarmeORT.BusinessLogic.Tests --settings .runsettings
dotnet test tests/FarmeORT.BusinessLogic.Tests --filter "FullyQualifiedName~EloCalculatorTests"
dotnet test tests/FarmeORT.Domain.Tests --filter "Name=NicknameShorterThanThreeCharsThrows"
```

Esos cuatro comandos son exactamente lo que ejecuta el runner: si pasan localmente, el PR pasa.

### Runner self-hosted

```bash
cd "255503-302873-308985-self-hosted-runner"
docker compose up --build -d
docker logs -f da2-self-hosted-runner    # debe terminar en "Listening for Jobs"
docker exec -it da2-self-hosted-runner dotnet --version   # debe ser 10.x
```

Requiere Docker Desktop corriendo (`docker info` falla con `npipe:////./pipe/dockerDesktopLinuxEngine` si no lo está). Los runners son un **pool compartido del equipo**: si ninguno está online, todos los PRs quedan en "Waiting for a runner". Si se regenera el PAT, actualizar `.env` y reiniciar el contenedor.

## Arquitectura

Un assembly por paquete lógico (lo exige el ítem "Independencia de librerías" de la letra). Solución en la raíz, proyectos en `src/` y `tests/`:

| Proyecto | Responsabilidad |
|---|---|
| `FarmeORT.WebApi` | Controllers, filtros (auth y excepciones), `Program.cs`, registro de DI |
| `FarmeORT.Domain` | Entidades y reglas puras: `User`, `Skill`, `Tournament`, `Registration`, `Battle`, `BattleTurn`, enums de estado |
| `FarmeORT.IBusinessLogic` / `FarmeORT.BusinessLogic` | Interfaces de servicios / casos de uso + ELO |
| `FarmeORT.IDataAccess` / `FarmeORT.DataAccess` | Interfaces de repositorios / EF Core Code First, `DbContext`, migrations |
| `FarmeORT.Models` | DTOs de request/response |
| `FarmeORT.Exceptions` | Excepciones de dominio, mapeadas a códigos HTTP en el filtro global |

**Dirección de dependencias** (invariante que no se rompe): la WebApi conoce las *interfaces*; las implementaciones conocen el dominio; nadie referencia a la WebApi. `WebApi` referencia `BusinessLogic` y `DataAccess` **únicamente** para registrarlos en DI — los controllers solo tipan contra `IBusinessLogic`.

Reglas de diseño que la rúbrica mira explícitamente:

- **Todo se inyecta por interfaz.** Servicios y repositorios se resuelven por `IXxx` en `Program.cs`.
- **Sin `try/catch` en controllers.** Las excepciones de dominio suben y un único filtro global las traduce a status + cuerpo de error.
- **`IEloCalculator` es punto de extensión obligatorio:** el servicio que finaliza la batalla lo recibe inyectado; una regla de ELO nueva = clase nueva + registro en DI, sin tocar el código de finalización.
- Controllers: `[Route("recurso")]` en minúscula y plural (sin `[controller]`), clase `sealed`, sin lógica de negocio.
- El data access se define por interfaces desde el día uno y la lógica se testea con Moq, para no bloquearse hasta que se dé EF Core en clase.

Tests: MSTest. `BusinessLogic.Tests` y `WebApi.Tests` con Moq (servicios/repos mockeados); `DataAccess.Tests` con EF Core Sqlite in-memory. **Todos** los proyectos de test necesitan `coverlet.collector` o el job Test falla.

## Contrato de la API

- Base `/api/v1`. Recursos en plural y minúscula, JSON `camelCase`, fechas ISO 8601.
- Acciones no-CRUD como sub-recursos: `POST /battles/{id}/turns`, `POST /battles/{id}/verdict`, `POST /tournaments/{id}/rounds`.
- Auth por header `Authorization` emitido en `POST /sessions`; filtro que devuelve 401 sin token / token inválido y 403 por rol insuficiente o recurso ajeno.
- **Frontera 400 vs 409** (decisión ya tomada, mantenerla consistente): 400 = request mal formado o violación de una regla del atributo en sí; 409 = request bien formado que choca con el estado del sistema (cupo lleno, ya inscripto, torneo no Abierto, no es tu turno, skill inactiva, duplicados).
- Cuerpo de error único en toda la API: `{ "status", "error", "message", "details" }`, donde `error` es un código estable (`TournamentNotOpen`, `AlreadyRegistered`, …). La letra exige "rechazada, indicando el motivo" en 1.5, 1.8, 1.9, 2.4 y 2.5.

El mapa completo de recursos, roles y responses está en `Guia 2`, sección 5.1.

## CI y flujo de trabajo

Dos workflows en `.github/workflows/` que reusan los de la cátedra (`IngSoft-DA2/workflows@self-hosted`, `runs-on: self-hosted`) y reciben `solution-name`:

- **Build:** `dotnet restore` + `dotnet build -c Release`.
- **Test:** `dotnet test` con cobertura XPlat, ReportGenerator, y comenta el PR con la tabla de cobertura (ese reporte va al PDF de TDD).
- **Analysis:** `dotnet format --verify-no-changes`.

GitFlow: `feature/<funcionalidad>` sale de `develop` y vuelve por PR; `release/1.0` → `main` solo el día de la entrega. `main` y `develop` protegidas: PR obligatorio, Build/Test/Analysis en verde, 1 approval de otro integrante, sin bypass. Nunca commitear directo a `develop` ni `main`, y nadie mergea su propio PR sin review.

Funcionalidades marcadas con `*` en la letra — **1.5 Inscripción, 1.8 Lanzar skill, 1.9 Fallar batalla, 2.2 Catálogo de skills, 2.5 Generar rondas/finalizar torneo** — exigen evidencia de TDD en el historial: commits separados por fase (`test:` rojo → `feat:` verde → `refactor:`), sin aplastar, y cobertura 90–100 %.

Cada decisión de diseño con impacto (capas, DI, excepciones, ELO extensible, emparejamiento, formato de token) se registra el mismo día en la **bitácora de diseño** (problema / alternativas / decisión y justificación / conceptos del curso / evidencia), marcando si la propuso una IA y qué se aceptó o rechazó. Este archivo y `CLAUDE.md` cuentan como evidencia de uso de IA en la entrega.

La colección Postman (`FarmeORT API` + environment con `baseUrl`, `token`, `adminToken`, `organizerToken`, `playerToken`) se actualiza en el mismo PR que agrega endpoints, no al final, y se exporta a `Datos/`.
