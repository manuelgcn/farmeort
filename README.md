# FarmeORT — Aura Battles

[![CI](https://github.com/manuelgcn/farmeort/actions/workflows/ci.yml/badge.svg)](https://github.com/manuelgcn/farmeort/actions/workflows/ci.yml)

FarmeORT runs tournaments of *aura battles*: two players take turns casting skills (dances,
gestures, memes) and the organizer decides who farmed more aura. Each verdict moves the
players' ELO, rounds are paired by ELO, and the tournament ends with a champion. It is a REST
Web API on .NET 10 (ASP.NET Core and EF Core over SQL Server) with an Angular single-page app.

University team project for *Diseño de Aplicaciones 2*, Universidad ORT Uruguay (2026), built
in two deliveries: the Web API in October and the Angular app with new features in November.
The UI and the design documents are in Spanish.

![Tournament detail with its champion and the bracket from the first round to the final](docs/screenshots/bracket.png)

## Highlights

- **1,436 automated tests, 99.9% line and 98.8% branch coverage** at delivery (migrations
  excluded): 246 on the domain, 492 on the services, 183 on data access, 489 on the Web API and
  26 on the importers. They need no database: data access runs on SQLite in memory, including
  concurrency tests across two contexts.
- **Written with TDD.** Inside-out, from the entity to the service (with Moq) to the controller
  and integration tests (`WebApplicationFactory`). The history has one commit per red and green
  step: 918 of them.
- **One assembly per logical package.** Controllers depend only on service interfaces,
  implementations depend on the domain, and nothing references the Web API.
- **Plugins loaded by reflection.** Skill importers (JSON and XML) are separate assemblies that
  the Web API does not reference. It discovers them in `Plugins/` at runtime, without
  recompiling or restarting, and the UI builds each importer's form from the parameters it
  declares. An import is not all-or-nothing: each rejected skill comes back with its reason.
- **Pluggable ELO.** The battle verdict receives `IEloCalculator` by injection, and ELO rules
  with their K factor (0 to 64) are data that each tournament picks.
- **Consistency.** Optimistic concurrency tokens on tournaments and users, and every audited
  change is saved in the same transaction as its audit entry.
- **One error contract.** No `try/catch` in controllers: domain exceptions reach a single filter
  that maps them to 400, 401, 403, 404 or 409 with the body `{ status, error, message, details }`.
- **Team workflow.** Gitflow with protected branches, every change through a reviewed pull
  request with build, test and format checks, and the work tracked in Jira.

## Features

- Anonymous visitors browse tournaments, their detail and the ELO ranking (overall and per
  tournament). Signing up makes you a Player; Organizers and Administrators are created by an
  Administrator.
- **Skills catalog** (Administrator): create, edit, activate and deactivate skills, and import
  them from JSON or XML files through the plugins.
- **Repertoire**: players declare the skills they can perform, with a level.
- **Tournaments**: capacity of 4, 8, 16, 32 or 64; mandatory skills; registration while Open;
  Open, In progress, Suspended (with a reason), Finished and Cancelled.
- **Rounds and battles**: rounds paired by ELO (first against last); a battle is eight
  alternating casts, then the organizer gives the verdict with a comment, or declares an
  abandonment. The organizer finishes the tournament once every battle is resolved.
- **Turn indicator** on the player's home page, and a **tournament bracket** from the first round
  to the champion.
- **Audit log** of skills and tournaments, searchable by entity and date range.

| | |
|---|---|
| ![Player home page listing the battles where it is their turn](docs/screenshots/turn-indicator.png) | ![Battle detail with its eight casts, waiting for the verdict](docs/screenshots/battle.png) |
| ![Skill import with four skills accepted and nine rejected, each with its reason](docs/screenshots/skill-import.png) | ![Audit log of a tournament: created, started, suspended and cancelled](docs/screenshots/audit-log.png) |

## Tech stack

- **Backend:** .NET 10, ASP.NET Core 10 Web API, Entity Framework Core 10 (Code First) on SQL
  Server, MSTest and Moq.
- **Frontend:** Angular 22, TypeScript, Bootstrap 5 and RxJS. It talks to the API only over HTTP,
  with the session token in the `Authorization` header.
- **Delivery:** deployed on IIS (API and SPA), CI with GitHub Actions.

## Architecture

| Project | Responsibility |
|---|---|
| `FarmeORT.WebApi` | Controllers, authentication, authorization and exception filters, dependency injection |
| `FarmeORT.Domain` | Entities and their rules: users, skills, tournaments, registrations, rounds, battles, ELO rules, audit log |
| `FarmeORT.IBusinessLogic` / `FarmeORT.BusinessLogic` | Service interfaces / use cases, ELO calculation and pairing |
| `FarmeORT.IDataAccess` / `FarmeORT.DataAccess` | Repository interfaces / EF Core context, repositories and migrations |
| `FarmeORT.Models` | Request and response DTOs |
| `FarmeORT.Exceptions` | Domain exceptions, one class per reason |
| `FarmeORT.SkillImporters.Abstractions` / `.Json` / `.Xml` | Importer contract, with no reference to the solution / the two importers, built into `Plugins/` |
| `frontend/` | Angular SPA, outside the .NET solution |

## Getting started

Requirements: [.NET 10 SDK](https://dotnet.microsoft.com/download), SQL Server (Express at
`.\SQLEXPRESS` by default) and Node 24.

```bash
dotnet tool install --global dotnet-ef
dotnet ef database update --project src/FarmeORT.DataAccess --startup-project src/FarmeORT.WebApi
dotnet build FarmeORT.slnx
dotnet run --project src/FarmeORT.WebApi --launch-profile http
```

Build the solution before running the API: that build is what copies the importers to the API's
`Plugins/` folder. The API listens on `http://localhost:5193/api/v1`. To use another SQL Server
instance, set the `ConnectionStrings__FarmeORT` environment variable. On Windows,
`Datos/cargar-con-datos.cmd` creates the database with test data instead (it needs `sqlcmd`).

```bash
cd frontend
npm ci
npx ng serve
```

The SPA runs on `http://localhost:4200`. On startup the API creates `admin@farmeort.local` /
`AdminPassword#123` (Administrator) and `organizador@farmeort.local` / `OrganizerPassword#123`
(Organizer); the test users are described in [`Datos/README.md`](Datos/README.md).

Tests:

```bash
dotnet test FarmeORT.slnx --settings .runsettings --collect:"XPlat Code Coverage"
```

The package delivered for IIS on 19 November 2026 (compiled API and SPA, plus the install
scripts in `Datos/`) is in the [`v2.0`](https://github.com/manuelgcn/farmeort/tree/v2.0) tag, under `Aplicación/`.

## Documentation (Spanish)

- [`docs/documentacion-ob2.md`](docs/documentacion-ob2.md): the design report, organized by the
  4+1 view model, with the NDepend metrics, extensibility and test coverage.
- [`docs/especificacion-api.md`](docs/especificacion-api.md): the API contract, resource by resource.
- [`docs/bitacora-de-diseno.md`](docs/bitacora-de-diseno.md): every design decision with its alternatives.
- [`docs/extensibilidad.md`](docs/extensibilidad.md): how to add an importer or an ELO rule.
- [`docs/diagramas/`](docs/diagramas): UML diagrams (Astah) with their PNG exports.
- [`Datos/postman/`](Datos/postman): the Postman collection used as API regression.

## Known limitations

- Tournament concurrency protection relies on every write going through
  `TournamentRepository.Update`, which renews its version token.
- After an importer is replaced or removed, the menu updates without a restart, but the previous
  assembly stays in memory until the API restarts, because an assembly loaded from bytes cannot
  be unloaded.
- An invalid route parameter (`GET /skills/abc`) or an unsupported verb answers 404 or 405
  without the common error body.
- Sessions do not expire; changing the password closes all of them.

## AI assistance

The team used Claude Code, Codex and OpenCode as coding assistants. Every change went through a
pull request reviewed by another team member, with build, tests and format checks passing; the
design report lists who used what and for which parts.

## Authors

- Manuel García Conde Neira ([@manuelgcn](https://github.com/manuelgcn), [LinkedIn](https://www.linkedin.com/in/manuelgcn), manu10.garciaconde@gmail.com)
- Juan Manuel Ciapessoni ([@JuanCiapessoni](https://github.com/JuanCiapessoni))
- Juan Manuel Rodríguez ([@JRodriguez035](https://github.com/JRodriguez035))

## License

[MIT](LICENSE).
