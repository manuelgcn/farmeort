# FarmeORT — Obligatorio 1 DA2

Web API REST de FarmeORT (Batallas de Aura). .NET 10 / ASP.NET Core 10 / EF Core 10.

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
| _(completar)_ | 302873 | _(completar)_ |
| Juan Manuel Ciapessoni | 308985 | JuanCiapessoni |

## Convención de ramas (GitFlow)

| Rama | Origen | Destino | Uso |
|---|---|---|---|
| `main` | — | — | Solo releases. |
| `develop` | `main` | — | Integración. Solo entra por PR. |
| `feature/<nombre>` | `develop` | `develop` | Una funcionalidad por rama. Ej.: `feature/skill-catalog`. |
| `release/1.0` | `develop` | `main` (y back-merge a `develop`) | Congelar para la entrega. |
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

Los workflows corren sobre runners **self-hosted**: cada integrante levanta el suyo según
`IngSoft-DA2/DA2-Tecnologia/github-self-hosted-runner-docker.md`. Si no hay ninguno online,
los PRs quedan en "Waiting for a runner".
