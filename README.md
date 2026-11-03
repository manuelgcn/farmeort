# FarmeORT — Obligatorio 2 DA2

FarmeORT (Batallas de Aura): Web API REST en .NET 10 / ASP.NET Core 10 / EF Core 10 y SPA en Angular.

## Main

![Build - Test - Main](https://github.com/IngSoft-DA2/255503-302873-308985/actions/workflows/build-test.yml/badge.svg?branch=main&event=push)
![Code Analysis - Main](https://github.com/IngSoft-DA2/255503-302873-308985/actions/workflows/code-analysis.yml/badge.svg?branch=main&event=push)

## Develop

![Build - Test - Develop](https://github.com/IngSoft-DA2/255503-302873-308985/actions/workflows/build-test.yml/badge.svg?branch=develop&event=push)
![Code Analysis - Develop](https://github.com/IngSoft-DA2/255503-302873-308985/actions/workflows/code-analysis.yml/badge.svg?branch=develop&event=push)

## Integrantes

| Nombre | Número de estudiante | Usuario GitHub |
|---|---|---|
| Manuel García Conde | 255503 | manuelgcn |
| Juan Manuel Rodríguez | 302873 | JRodriguez035 |
| Juan Manuel Ciapessoni | 308985 | JuanCiapessoni |

## Contenido de la entrega (release 1.0)

| Carpeta | Qué tiene |
|---|---|
| `src/`, `tests/`, `FarmeORT.slnx` | Código fuente (un assembly por paquete lógico) y pruebas MSTest + Moq, separadas del código productivo. |
| `Aplicación/` | API compilada en Release, lista para ejecutar o desplegar en IIS. |
| `Datos/` | Scripts SQL de la base vacía y con datos de prueba, colección y environment de Postman, y `.cmd` para cargar la base y levantar la API. La guía de instalación está en [`Datos/README.md`](Datos/README.md). |
| `docs/` | Bitácora de diseño, especificación de la API y diagramas UML (fuentes de los PDFs entregados en Gestión). |

## Ejecutar la entrega

Requiere SQL Server Express en `.\SQLEXPRESS`, `sqlcmd` y el ASP.NET Core Runtime 10.

1. `Datos/cargar-con-datos.cmd` (o `cargar-vacia.cmd`): crea la base `FarmeORT`.
2. `Datos/levantar-api.cmd`: levanta la API en `http://localhost:5193/api/v1`.
3. Importar en Postman los dos JSON de `Datos/postman/` y elegir el environment `FarmeORT local`.

Usuarios iniciales: `admin@farmeort.local` / `AdminPassword#123` (Administrador) y `organizador@farmeort.local` / `OrganizerPassword#123` (Organizador). Los demás usuarios de prueba están descritos en la guía de `Datos/`.

## Errores conocidos

- OD2-96 sigue pendiente de aceptación: los tokens Guid de `Tournament` y `User` detectan versiones obsoletas del agregado y de sus jugadores; el fallo persiste veredicto, inscripción y ambos ELO en un solo guardado. Un índice único filtrado impide inscripciones Accepted duplicadas por torneo/jugador. Los usuarios existentes adjuntados desde un torneo desconectado se tratan como referencias de solo lectura. Falta traducir los conflictos a HTTP 409: actualmente las excepciones de concurrencia o unicidad sin traducir llegan como 500. Las escrituras que evitan `TournamentRepository.Update` no renuevan el token del torneo ni protegen su cupo; la validación real en SQL Server sigue pendiente.
- Un torneo Abierto cuya fecha de inicio ya pasó no se puede modificar: la regla "inicio no anterior a hoy" se aplica también al modificar.
- Si una skill obligatoria se desactiva, no se puede conservarla y quitar la otra.
- Un usuario anónimo puede consultar las rondas y las skills obligatorias de un torneo Cancelado.

## Convención de ramas (GitFlow)

| Rama | Origen | Destino | Uso |
|---|---|---|---|
| `main` | — | — | Solo releases. |
| `develop` | `main` | — | Integración. Solo entra por PR. |
| `feature/OD2-XX-slug` | `develop` | `develop` | Un ticket por rama, con su clave de Jira. Ej.: `feature/OD2-101-reglas-elo`. PR titulado `OD2-XX: …`. |
| `fix/OD2-XX-slug` | `develop` | `develop` | Un error por rama, con el test rojo que lo reproduce. |
| `release/2.0` | `develop` | `main` (y back-merge a `develop`) | Congelar para la entrega del Ob2 (la del Ob1 fue `release/1.0`). |
| `hotfix/<nombre>` | `main` | `main` + `develop` | Solo después de la entrega. |

Nada entra a `develop` ni a `main` sin Pull Request, review de otro integrante y los checks `Build`, `Test` y `Analysis` en verde.

## Desarrollo

```bash
dotnet restore FarmeORT.slnx
dotnet build FarmeORT.slnx -c Release
dotnet test FarmeORT.slnx --settings .runsettings --collect:"XPlat Code Coverage"
dotnet format FarmeORT.slnx --verify-no-changes
```

`dotnet format FarmeORT.slnx` antes de cada push: el check `Analysis` falla con cualquier archivo mal formateado.

### Frontend Angular

El front va en `frontend/`, fuera de `FarmeORT.slnx`. La carpeta se crea con el proyecto base (OD2-117); hasta entonces estos comandos no aplican.

```bash
cd frontend
npm ci
npx ng serve
npx ng build
```

Antes de cada push, `ng build` tiene que terminar sin errores: el CI de la cátedra solo compila .NET.

Los workflows corren sobre runners **self-hosted**: cada integrante levanta el suyo según
`IngSoft-DA2/DA2-Tecnologia/github-self-hosted-runner-docker.md`. Si no hay ninguno online,
los PRs quedan en "Waiting for a runner".
