# Datos: base de datos, API y Postman

## Qué hay en esta carpeta

| Archivo | Para qué |
|---|---|
| `cargar-con-datos.cmd` | Doble clic: deja la base `FarmeORT` con el esquema y los datos de prueba. |
| `cargar-vacia.cmd` | Doble clic: deja la base `FarmeORT` con el esquema y sin datos. |
| `importacion/` | `skills.json` y `skills.xml` para los importadores de skills: cuatro válidas, siete inválidas (una por motivo) y dos duplicadas por archivo. |
| `levantar-api.cmd` | Doble clic: levanta la API publicada (`Aplicación/`) en `http://localhost:5193/api/v1` sobre la base `FarmeORT`, sin tocar los datos. |
| `postman/` | Colección `FarmeORT API` y environment `FarmeORT local`. |
| `sql/` | Scripts `FarmeORT-datos.sql` y `FarmeORT-vacia.sql`, el generador de esos scripts y `recrear-base.cmd`, que usan los dos `cargar-*.cmd`. |

## Uso rápido

1. Doble clic en **`cargar-con-datos.cmd`** (o en **`cargar-vacia.cmd`**). Pide confirmación, **borra** la base `FarmeORT` si existe y la vuelve a crear. Al terminar pregunta si levantar la API.
2. Si no se levantó en el paso anterior, doble clic en **`levantar-api.cmd`**. La ventana queda abierta con la API corriendo; cerrarla la frena.
3. En Postman importar los dos JSON de `postman/` y elegir el environment `FarmeORT local`.

Para volver a empezar de cero: cerrar la ventana de la API y repetir el paso 1. Cerrar la API antes de recargar la base.

Requisitos: SQL Server Express en `.\SQLEXPRESS` (probado con SQL Server Express 2025), `sqlcmd` y el ASP.NET Core Runtime 10. Con otra instancia o nombre de base, definir antes las variables `SERVER` y `DB` en la consola y ejecutar los `.cmd` desde ella; por ejemplo `set SERVER=(localdb)\MSSQLLocalDB`.

La base vacía no tiene usuarios hasta que arranca la API: el bootstrap crea el administrador y el primer organizador. Sobre la base con datos conserva esas identidades sin duplicarlas. Las dos bases traen la regla de ELO 1, `Estándar` con K = 32, que carga la migración `AddEloRules`. Ambos torneos de demostración la referencian por `EloRuleId = 1`; el torneo no guarda una copia de K. La nueva migración asigna esa misma referencia a los torneos anteriores, sin modificar las reglas guardadas.

## Sin los .cmd

Desde la raíz del repo, en PowerShell. Los scripts SQL crean una base **nueva**: si el nombre ya existe, se detienen sin tocarla.

```powershell
sqlcmd -S '.\SQLEXPRESS' -E -C -b -f 65001 -v DatabaseName=FarmeORT -i Datos/sql/FarmeORT-datos.sql
# o, sin datos:
sqlcmd -S '.\SQLEXPRESS' -E -C -b -f 65001 -v DatabaseName=FarmeORT -i Datos/sql/FarmeORT-vacia.sql

$env:ConnectionStrings__FarmeORT='Server=.\SQLEXPRESS;Database=FarmeORT;Trusted_Connection=True;TrustServerCertificate=True'
dotnet Aplicación/FarmeORT.WebApi.dll --urls http://localhost:5193
# o, desde fuentes:
dotnet run --project src/FarmeORT.WebApi --launch-profile http
```

En SSMS: **Consulta → Modo SQLCMD** y `:setvar DatabaseName "FarmeORT"` antes de ejecutar el archivo. Los scripts son UTF-8 con BOM; `-f 65001` conserva los acentos. El seed se inserta en una transacción.

`Aplicación/` es la publicación de la entrega: `dotnet publish src/FarmeORT.WebApi -c Release -r win-x64 --self-contained false -p:DebugType=none -o Aplicación`. Trae el `web.config` sin WebDAV y no incluye `appsettings.Development.json`. En IIS: instalar el ASP.NET Core Hosting Bundle 10, copiar `Aplicación/` a `C:\inetpub\wwwroot`, crear el sitio con un application pool en **Sin código administrado** y dar acceso a la base al login `IIS APPPOOL\<pool>`. La connection string de `Aplicación/appsettings.json` apunta a `.\SQLEXPRESS` y a la base `FarmeORT`.

## Usuarios de demostración

| ID | Email | Rol | Contraseña |
|---|---|---|---|
| 1 | admin@farmeort.local | Administrator | `AdminPassword#123` |
| 2 | organizador@farmeort.local | Organizer | `OrganizerPassword#123` |
| 3 | organizador2@farmeort.local | Organizer | `OrganizerPassword#123` |
| 4–11 | jugador1@farmeort.local … jugador8@farmeort.local | Player | `PlayerPassword#123` |

Son credenciales públicas de prueba. En la base solo se almacenan hashes compatibles con ASP.NET Identity V3, con salt independiente por usuario. `POST /sessions` recibe `email` y `password`; enviar el token devuelto en `Authorization: <token>`, sin prefijo `Bearer`.

## Escenarios incluidos

- Regla de ELO 1, `Estándar` con K = 32 (la del Ob1).
- Skills 1–4 (`AURA01`–`AURA04`) activas: Gestual, Vocal, Baile y Meme. Skills 5–6 inactivas.
- Ocho jugadores, cada uno con las cuatro skills activas declaradas: 32 entradas de repertorio, niveles 2–5 y fecha diez días anterior a la restauración.
- Torneo 1, `COPA01`: `Open`, organizador 2, cupo 8, ocho inscripciones aceptadas y obligatorias `[1,2]`. Comienza siete días después de restaurar.
- Torneo 2, `COPA02`: `InProgress`, organizador 3, cupo 8, ocho inscripciones originales y obligatorias `[1,2]`. Comienza el día anterior a restaurar. Tiene la ronda 1 con cuatro batallas, todas con ocho turnos alternados y cuatro skills distintas por jugador.
- Batallas 1 y 2: `Finished`. Ganadores: jugadores 1 y 3 (IDs 4 y 6), ELO 1216; perdedores: jugadores 2 y 4 (IDs 5 y 7), ELO 1184 e inscripción eliminada únicamente en `COPA02`. ELO previo 1200; cambio ±16 según K=32.
- Batallas 3 y 4: `InArbitration`, sin ganador, comentario ni fecha de fallo. Los otros cuatro jugadores mantienen ELO 1200. El segundo organizador puede fallarlas y luego generar la próxima ronda.

La primera ronda está jugada pero tiene dos fallos pendientes: aún no se puede generar la segunda. Fechas y horas se calculan al restaurar (UTC), por lo que el ejemplo abierto sigue siendo futuro. Consultas iniciales: `GET /tournaments/1`, `GET /tournaments/2`; las consultas autenticadas de batallas usan las credenciales del participante o del organizador correspondiente.

## Postman

Con la API levantada, en Postman ejecutar **toda** la colección en orden con el Runner, o desde la raíz del repo:

```powershell
npx --yes newman run 'Datos/postman/FarmeORT API.postman_collection.json' -e Datos/postman/FarmeORT.postman_environment.json
```

Los POST y PUT de torneos incluyen `eloRuleId`, obligatorio y positivo. La carpeta `battles` crea su propia regla K = 48, resuelve una batalla con variación ±24, cambia K a 0 durante el torneo y comprueba que la siguiente conserva ambos ELO pero cuenta victoria/derrota; también verifica que el primer fallo conserva su historia. Los rechazos por regla faltante, nula, no positiva, de tipo incorrecto e inexistente están en `tournaments`.

Las carpetas preparan sus propios usuarios, códigos y tokens: no editar IDs ni tokens a mano. Se puede repetir sin recargar la base. Para otro puerto: `--env-var baseUrl=http://localhost:5198/api/v1`.

La carpeta `player-turn-battles (OD2-130)` se ejecuta completa e independientemente. Prepara cinco jugadores (uno sin torneos), cuatro skills y dos torneos mediante endpoints. Comprueba turnos propios entre torneos, rival/ajenos, representación/orden/caché, variantes de query y precedencia 401/403; lanza hasta InArbitration y verifica la siguiente consulta de ambos jugadores. Incluye fallo y cancelación usando sus contratos existentes y cierra las sesiones creadas. No usa SQL para fabricar estados. Suspendido/reanudación requiere OD2-109/110 y no se verifica en esa carpeta.

Verificación local del 13/11/2026: Newman 6.2.3 contra API Release `22b2644`, SQL Server Express en base aislada `FarmeORT_QA130_20261113`: **89 solicitudes, 206 aserciones, cero fallos**. Ejecutar solo esta carpeta con `--folder 'player-turn-battles (OD2-130)'`; no necesita los datos del Demo video.

La primera carpeta, `Demo video (OD2-48)`, es el recorrido corto del video: 45 pasos numerados que van del login al ranking, con al menos dos rechazos de cada funcionalidad `*`. Necesita la base con datos (usa las skills 1–4 y los jugadores `jugador5`–`jugador8`).

La carpeta `skill-importers` usa el primer importador que encuentra (`JSON`, si están los dos). La importación completa se saltea salvo que se pase la ruta del archivo de ejemplo: `--env-var importSourcePath=C:/<repo>/Datos/importacion/skills.json`.

## Importar skills

Los importadores `JSON` y `XML` son plugins: la API no los referencia y los carga desde `Plugins/`, junto a su dll. Al compilar la solución (`dotnet build FarmeORT.slnx -c Release`) cada importador copia su dll a `src/FarmeORT.WebApi/bin/Release/net10.0/Plugins/`, y `dotnet publish src/FarmeORT.WebApi -c Release -o <carpeta>`, con o sin `-r win-x64`, copia esa carpeta a `<carpeta>/Plugins/`. Si el publish avisa que no hay importadores, falta compilar la solución en esa configuración. Copiar una dll a `Plugins/` con la API corriendo alcanza para que aparezca en el menú.

El parámetro `path` es la **ruta absoluta del archivo en el servidor** (por ejemplo `C:\<repo>\Datos\importacion\skills.xml`). Cada archivo de ejemplo trae cuatro skills válidas, siete inválidas (código corto, código con símbolos, sin nombre, descripción corta, categoría inexistente y dos dificultades fuera de regla) y dos duplicadas: una repite un código del mismo archivo y la otra (`aura01` en JSON, `aura02` en XML) repite una skill de la base con datos. Sobre la base vacía esa última entra. Los códigos válidos de un archivo no chocan con los del otro, así que se pueden importar los dos.

## Regenerar los scripts SQL

```powershell
node Datos/sql/generar-scripts.cjs
```

Ejecuta `dotnet ef migrations script`, agrega la creación protegida de la base y arma el script con datos con el mismo esquema más el seed. Requiere las herramientas de EF y genera salts nuevos cada vez. Regenerar después de cambiar migraciones y volver a correr la colección completa.

Actualización OD2-152 (14/11/2026): ambos scripts incluyen `AddTournamentSuspensionReason` y `AddAuditLogEntityRangeIndex`, que crea el índice no único `(EntityType, EntityId, OccurredAt)` de AuditLogs. El seed de demostración se conserva; las auditorías sintéticas de rendimiento permanecen exclusivamente en QA. El script con datos se instaló en una base nueva y la colección completa terminó con **757 solicitudes / 1993 aserciones / 0 fallos**. **OD2-144 deberá generar y verificar el corte final después de las migraciones restantes**; esta actualización no constituye el empaquetado final.

## Validación de OD2-102 — 06/11/2026

- Ambos scripts definitivos se instalaron en bases nuevas e independientes de SQL Server Express con la receta de arriba, sin añadir sqlcmd -I. El encabezado fija QUOTED_IDENTIFIER ON, necesario para el índice filtrado de inscripciones aceptadas.
- La base vacía conserva las tablas de negocio vacías antes de iniciar la API y contiene la regla 1 precargada. La relación de torneo a regla es NOT NULL, tiene clave foránea y no deja un default implícito.
- La base con datos mantiene los 11 usuarios, seis skills, 32 declaraciones, dos torneos referenciando la regla 1, 16 inscripciones, una ronda, cuatro batallas, ocho participantes y 32 turnos. Los resultados históricos 1216/1184 se conservan.
- La actualización desde el esquema anterior rellena la FK de los torneos existentes y conserva exactamente las 12 tablas de datos previos, incluido el nombre/K editados de la regla 1. El backfill usa SQL dinámico para poder ejecutarse también en el script por batches que genera EF.

- Newman contra la API local de OD2-102 y la base vacía recién instalada: las diez carpetas excepto Demo video completaron **553 requests y 1492 assertions, cero fallos**. La demo depende del seed del Ob1 y se excluyó de esta corrida.

## Validación realizada el 08/10/2026

- Restauración de ambos scripts desde cero en bases independientes de SQL Server Express: correcta, con ocho migraciones aplicadas. La base vacía mantiene cero usuarios antes del arranque de la API.
- Seed: 11 usuarios, seis skills (dos inactivas), 32 declaraciones, dos torneos, 16 inscripciones, una ronda, cuatro batallas, ocho participantes y 32 turnos.
- Login HTTP de los 11 usuarios: 200. Lectura del torneo con ronda, ganadores y eliminados: correcta. Acentos UTF-8 conservados.
- Newman, colección completa sobre el seed restaurado: **557 requests y 1.242 assertions, cero fallos, sin requests omitidos**, contra la API publicada de `Aplicación/`. Se usó el environment entregado, cambiando únicamente el puerto a 5199 para no interferir con otra API local. El log local está en `Datos/validacion-newman.log` (ignorado por Git).
- Reejecución sobre una base existente: rechazada antes de modificarla; la base vacía conservó cero usuarios y ocho migraciones.
- `cargar-vacia.cmd`, `cargar-con-datos.cmd` y de nuevo `cargar-vacia.cmd` sobre la misma base: 0, 11 y 0 usuarios, con ocho migraciones. Responder N a la confirmación no toca la base. `levantar-api.cmd` sobre la base con datos y la carpeta demo de Postman: 0 fallos.

Pendiente para el criterio de aceptación de Jira: que otro integrante repita la instalación y la colección en su propia máquina. Esta validación local no sustituye esa comprobación independiente.
