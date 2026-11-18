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

## Contenido de la entrega (release 2.0)

| Carpeta | Qué tiene |
|---|---|
| `src/`, `tests/`, `FarmeORT.slnx` | Código fuente de la API (un assembly por paquete lógico) y pruebas MSTest + Moq, separadas del código productivo. |
| `frontend/` | Código fuente de la SPA Angular, fuera de `FarmeORT.slnx`. |
| `Aplicación/` | API compilada en Release con los importadores en `Plugins/`, y la SPA Angular compilada en `spa/`, lista para desplegar en IIS. |
| `Datos/` | Scripts SQL de la base vacía y con datos de prueba, archivos de ejemplo para importar skills, colección y environment de Postman, y `.cmd` para instalar en IIS, cargar la base y levantar la API. La guía de instalación está en [`Datos/README.md`](Datos/README.md). |
| `docs/` | `documentacion-ob2.md` (fuente del PDF entregado en Gestión), bitácora de diseño, especificación de la API, guía de extensibilidad y diagramas UML. |

## Ejecutar la entrega

### En IIS (API y SPA)

Requiere IIS con el ASP.NET Core 10 Hosting Bundle y URL Rewrite, SQL Server Express en `.\SQLEXPRESS` y `sqlcmd`.

1. Clic derecho en `Datos\instalar-iis.cmd` → **Ejecutar como administrador**. Copia `Aplicación/` a IIS, borra y vuelve a crear la base `FarmeORT` con los datos de prueba, detecta la IP de la máquina (o usa la de `-Ip 10.0.0.15`), la escribe en la SPA como dirección de la API y comprueba las dos URL. Al terminar imprime la de la SPA, `http://<IP>:8080`, y la de la API, `http://<IP>:5193/api/v1/tournaments`.
2. Abrir la URL de la SPA que imprimió el instalador, `http://<IP>:8080`.

La guía completa, con los pasos a mano y el acceso desde una segunda máquina, está en [`Datos/README.md`](Datos/README.md).

### En desarrollo, sin IIS

Requiere SQL Server Express en `.\SQLEXPRESS`, `sqlcmd`, el SDK de .NET 10 y Node 24. Usa el mismo puerto 5193 que la instalación en IIS: se levanta una API o la otra.

1. `Datos/cargar-con-datos.cmd` (o `cargar-vacia.cmd`): crea la base `FarmeORT`. Cuando pregunte si levantar la API, responder **N**.
2. API, desde la raíz del repo: `dotnet build FarmeORT.slnx` y después `dotnet run --project src/FarmeORT.WebApi --launch-profile http`. Queda en `http://localhost:5193/api/v1`. El build de la solución va primero porque es el que copia los importadores a `Plugins/`.
3. SPA, desde `frontend/`: `npm ci` y `npx ng serve`. Queda en `http://localhost:4200`.

Sin el SDK, `Datos/levantar-api.cmd` levanta la API ya compilada de `Aplicación/` en el mismo puerto; alcanza con el ASP.NET Core Runtime 10. Para probar la API con Postman, importar los dos JSON de `Datos/postman/` y elegir el environment `FarmeORT local`.

Usuarios iniciales: `admin@farmeort.local` / `AdminPassword#123` (Administrador) y `organizador@farmeort.local` / `OrganizerPassword#123` (Organizador). Los demás usuarios de prueba están descritos en la guía de `Datos/`.

## Errores conocidos

Todas las funcionalidades de las dos letras están implementadas. Limitaciones conocidas:

- La protección de concurrencia de un torneo depende de que toda escritura pase por `TournamentRepository.Update`, que renueva su token de versión.
- Al reemplazar o quitar un importador, el menú se actualiza sin reiniciar, pero el assembly anterior queda en memoria hasta reiniciar la API, porque lo cargado desde bytes no se descarga (aceptado en el foro el 28/10).
- Un parámetro de ruta de tipo inválido (`GET /skills/abc`) o un verbo no soportado responde 404 o 405 sin el cuerpo de error único.
- Las sesiones no vencen (la letra no lo pide); cambiar la contraseña las cierra todas.
- No se impide que un jugador tenga batallas abiertas en dos torneos: la letra no lo define.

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

El front va en `frontend/`, fuera de `FarmeORT.slnx`.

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
