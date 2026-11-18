# Datos: instalación, base de datos y Postman

## Instalación en IIS (defensa, dos máquinas)

La **máquina 1** tiene SQL Server, la API y la SPA, cada una en su sitio de IIS. La **máquina 2** solo abre el navegador. Los puertos son fijos: así, el día de la defensa, lo único que cambia es la IP.

| Qué | Sitio de IIS | Carpeta física | Puerto |
|---|---|---|---|
| API | `FarmeORT-API` | `C:\inetpub\wwwroot\FarmeORT` | `5193` |
| SPA Angular | `FarmeORT-SPA` | `C:\inetpub\wwwroot\FarmeORT\spa` | `8080` |

`Aplicación/` contiene:
- la API publicada en Release, con `web.config` sin WebDAV y `appsettings.json` sin el archivo de desarrollo;
- `Plugins/`, con los importadores `FarmeORT.SkillImporters.Json.dll` y `FarmeORT.SkillImporters.Xml.dll`. El contrato `FarmeORT.SkillImporters.Abstractions.dll` está en la raíz, no en `Plugins/`;
- `spa/`, el build de producción de Angular (`ng build`) con su `web.config` de URL Rewrite.

Todas las rutas de esta guía se copian tal cual, con las barras invertidas de Windows: `.\SQLEXPRESS`, `C:\inetpub\wwwroot`.

**Camino rápido:** después del paso 0, clic derecho en `Datos\instalar-iis.cmd` → **Ejecutar como administrador**. Hace los pasos 1 a 7: borra y recrea la base con datos (`-BaseVacia` para la vacía), detecta la IP (`-Ip 10.0.0.15` para forzarla), usa `.\SQLEXPRESS` (`-Servidor <instancia>` para otra: también la escribe en la connection string), desbloquea `modules` y `handlers` de IIS, abre el firewall y prueba la API y la SPA por IP. Al terminar muestra la URL para la máquina 2: queda solo el paso 8. Se puede repetir. En el ensayo de OD2-146 (17/11/2026), con IIS recién instalado y el Hosting Bundle 10, URL Rewrite y SQL Server Express ya instalados, el script tardó 7 s. Si falla, seguir los pasos a mano.

### 0. Verificar la máquina 1 (2 min)

1. **IIS** (`inetmgr`) → servidor → **Módulos**: tiene que aparecer `AspNetCoreModuleV2`. Si no aparece, instalar el **ASP.NET Core 10 Hosting Bundle** (el runtime, no el SDK) y ejecutar `iisreset` en una consola de administrador.
2. **URL Rewrite**: tiene que existir `%SystemRoot%\system32\inetsrv\rewrite.dll`. Si no existe, instalar el módulo desde <https://www.microsoft.com/en-us/download/details.aspx?id=47337>.
3. **SQL Server Express** con la instancia `.\SQLEXPRESS`. Si no está instalado: instalador de SQL Server 2025 Express, instalación **Básica**, nombre de instancia `SQLEXPRESS`. Además, SSMS o `sqlcmd`.

### 1. Copiar los archivos (1 min)

1. Copiar la carpeta `Aplicación` del repo a `C:\inetpub\wwwroot` y renombrarla a `FarmeORT`. El resultado es `C:\inetpub\wwwroot\FarmeORT\FarmeORT.WebApi.dll` y `C:\inetpub\wwwroot\FarmeORT\spa\index.html`.
2. Para importar skills: copiar `Datos\importacion` a `C:\inetpub\wwwroot\importacion`. El importador lee el archivo desde el servidor, con la identidad del sitio, y `wwwroot` ya tiene permisos de lectura.

### 2. Base de datos (2 min)

Doble clic en `Datos\cargar-con-datos.cmd` (o en `cargar-vacia.cmd`). Cuando pregunte si levantar la API, responder **N**: la API la levanta IIS.

Sin `sqlcmd`, desde SSMS:
1. Conectarse a `.\SQLEXPRESS`.
2. Abrir `Datos\sql\FarmeORT-datos.sql`.
3. **Consulta → Modo SQLCMD**.
4. Agregar `:setvar DatabaseName "FarmeORT"` como primera línea y ejecutar.

### 3. IP de la máquina 1

`Win + R` → `cmd` → `ipconfig`. Anotar la **Dirección IPv4**, por ejemplo `10.0.0.15`. En lo que sigue, `<IP>` es esa dirección.

### 4. Sitio de la API (2 min)

0. En una consola de **administrador**, desbloquear las secciones que usa el `web.config` de la API. Un IIS recién instalado las trae bloqueadas, y sin esto la API da 500.19 (`0x80070021`):

   ```bat
   %windir%\system32\inetsrv\appcmd unlock config -section:system.webServer/modules
   %windir%\system32\inetsrv\appcmd unlock config -section:system.webServer/handlers
   ```

1. En IIS: **Sitios → Agregar sitio web**.
   - Nombre: `FarmeORT-API`.
   - Ruta de acceso física: `C:\inetpub\wwwroot\FarmeORT`.
   - Puerto: `5193`.
2. **Grupos de aplicaciones** → `FarmeORT-API` → **Configuración básica** → Versión de .NET CLR: **Sin código administrado**.
3. Dar acceso a la base al usuario del sitio. En SSMS, conectado a `.\SQLEXPRESS`, ejecutar:

   ```sql
   CREATE LOGIN [IIS APPPOOL\FarmeORT-API] FROM WINDOWS;
   ALTER SERVER ROLE sysadmin ADD MEMBER [IIS APPPOOL\FarmeORT-API];
   ```

   Es lo que indica la guía de la cátedra. Va a nivel de servidor, así que sobrevive si después se recarga la base con los `.cmd`.
4. La connection string de `C:\inetpub\wwwroot\FarmeORT\appsettings.json` ya apunta a `Server=.\\SQLEXPRESS;Database=FarmeORT`. Dentro del JSON la barra va **doble**. Con otra instancia, cambiar solo el nombre del servidor.

### 5. CORS: agregar el origen de la SPA (1 min)

Editar `C:\inetpub\wwwroot\FarmeORT\appsettings.json` con el Bloc de notas:

```json
"Cors": {
  "AllowedOrigins": [ "http://localhost:4200", "http://localhost:8080", "http://<IP>:8080" ]
},
```

- Cada origen se escribe **exacto**: esquema, IP y puerto, sin barra final. Si la SPA se publicara en el puerto 80, el origen va sin puerto: `http://<IP>`.
- La API lee CORS una sola vez, al arrancar. Después de guardar el archivo, ir a IIS → **Grupos de aplicaciones** → `FarmeORT-API` → **Reciclar**.

### 6. Sitio de la SPA (1 min)

1. En IIS: **Agregar sitio web**.
   - Nombre: `FarmeORT-SPA`.
   - Ruta de acceso física: `C:\inetpub\wwwroot\FarmeORT\spa`.
   - Puerto: `8080`.
2. Su `web.config` reescribe cualquier ruta a `index.html`. Así, recargar `/tournaments/1` no da 404.

### 7. IP de la API en la SPA (1 min)

La URL de la API se compila dentro de un `.js` de `spa`. Con `esbuild` **no queda en `main*.js`** sino en uno de los `chunk-*.js`, y el nombre cambia en cada build. Hay que buscar el texto `localhost:5193` y reemplazarlo por `<IP>:5193`. En PowerShell, cambiando solo la IP:

```powershell
$ip = '10.0.0.15'
Get-ChildItem 'C:\inetpub\wwwroot\FarmeORT\spa\*.js' | Where-Object { Select-String -LiteralPath $_.FullName -Pattern 'localhost:5193' -SimpleMatch -Quiet } | ForEach-Object { [IO.File]::WriteAllText($_.FullName, ([IO.File]::ReadAllText($_.FullName) -replace 'localhost:5193', "${ip}:5193")); $_.Name }
```

Imprime el archivo que cambió. A mano, con Notepad++: **Buscar → Buscar en archivos**, buscar `localhost:5193` en `C:\inetpub\wwwroot\FarmeORT\spa`, abrir el archivo que aparece y reemplazar.

### 8. Máquina 2 (1 min)

1. **Desactivar el proxy**: Configuración → Red e Internet → Proxy, o desde Chrome. La opción se reactiva sola cada tanto: si en medio de la defensa deja de responder, revisarlo primero.
2. Probar la API: `http://<IP>:5193/api/v1/tournaments` tiene que devolver JSON.
3. Abrir `http://<IP>:8080` e ingresar, por ejemplo con `admin@farmeort.local`. Si se había abierto antes del paso 7, recargar con `Ctrl + F5`, porque el nombre del `.js` editado no cambia.

### Si algo falla

| Síntoma | Causa y arreglo |
|---|---|
| 500.19 en la SPA | Falta URL Rewrite (paso 0.2). Instalarlo y reiniciar el sitio. |
| 500.19 en la API con código `0x80070021` ("Esta sección de configuración no puede utilizarse en esta ruta") | IIS bloquea `modules` y `handlers`. En una consola de administrador: `%windir%\system32\inetsrv\appcmd unlock config -section:system.webServer/modules` y lo mismo con `-section:system.webServer/handlers`. `instalar-iis.cmd` ya lo hace. |
| 500.31 en la API | El Hosting Bundle es de otra versión de .NET. Instalar el de **ASP.NET Core 10** y ejecutar `iisreset`. |
| 500.19 o 500.21 en la API con otro código | Falta el Hosting Bundle, o se instaló antes que IIS. Instalarlo de nuevo y ejecutar `iisreset`. |
| 500.30 en la API | La API no arranca. Casi siempre es el login `IIS APPPOOL\FarmeORT-API` (paso 4.3) o la connection string. Para ver el error, poner `stdoutLogEnabled="true"` en `C:\inetpub\wwwroot\FarmeORT\web.config` y crear la carpeta `logs` al lado. |
| La SPA carga, pero el login dice "No se pudo conectar con la API.", o la consola del navegador muestra `CORS` | Falta el origen exacto en `Cors:AllowedOrigins` (paso 5) o no se recicló el pool. |
| Las peticiones siguen yendo a `localhost:5193` | No se reemplazó la IP (paso 7), o el navegador usa la copia vieja (`Ctrl + F5`). |
| La máquina 2 no llega, pero la máquina 1 sí | Proxy de la máquina 2, o el firewall de la máquina 1. En una consola de administrador: `netsh advfirewall firewall add rule name="FarmeORT" dir=in action=allow protocol=TCP localport=5193,8080`. |
| `PUT` o `PATCH` dan 405 | WebDAV activo: verificar que se copió el `web.config` de `Aplicación`. |
| El menú de importación aparece vacío | Falta `C:\inetpub\wwwroot\FarmeORT\Plugins\` con las dos dll. |

### Regenerar `Aplicación/`

Desde la raíz del repo, después del último cambio de código:

```powershell
Remove-Item -Recurse -Force Aplicación
dotnet build FarmeORT.slnx -c Release
dotnet publish src/FarmeORT.WebApi -c Release -r win-x64 --self-contained false -p:DebugType=none -o Aplicación
cd frontend; npx ng build; cd ..
Copy-Item -Recurse frontend/dist/farmeort/browser Aplicación/spa
```

- El `build` de la solución va primero: el publish copia `Plugins/` desde `src/FarmeORT.WebApi/bin/Release/net10.0/Plugins/`, y si no hay nada ahí solo avisa.
- `ng build` usa la configuración de producción por defecto. `--prod` ya no existe en Angular.

## Qué hay en esta carpeta

| Archivo | Para qué |
|---|---|
| `cargar-con-datos.cmd` | Doble clic: deja la base `FarmeORT` con el esquema y los datos de prueba. |
| `cargar-vacia.cmd` | Doble clic: deja la base `FarmeORT` con el esquema y sin datos. |
| `instalar-iis.cmd` | Clic derecho → Ejecutar como administrador: instala la API y la SPA en el IIS de esta máquina (pasos 1 a 7 de la guía de IIS). |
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

La base vacía no tiene usuarios hasta que arranca la API: el bootstrap crea el administrador y el primer organizador. Sobre la base con datos conserva esas identidades sin duplicarlas. Las dos bases traen la regla de ELO 1, `Estándar` con K = 32, que carga la migración `AddEloRules`; la base con datos suma `Competitivo` y `Exhibición`. Cada torneo referencia su regla por `EloRuleId` y no guarda una copia de K.

## Sin los .cmd

Desde la raíz del repo, en PowerShell. Los scripts SQL crean una base **nueva**: si el nombre ya existe, se detienen sin tocarla.

```powershell
sqlcmd -S '.\SQLEXPRESS' -E -C -b -f 65001 -v DatabaseName=FarmeORT -i Datos/sql/FarmeORT-datos.sql
# o, sin datos:
sqlcmd -S '.\SQLEXPRESS' -E -C -b -f 65001 -v DatabaseName=FarmeORT -i Datos/sql/FarmeORT-vacia.sql

$env:ConnectionStrings__FarmeORT='Server=.\SQLEXPRESS;Database=FarmeORT;Trusted_Connection=True;TrustServerCertificate=True'
# desde dentro de Aplicación, para que la API lea su appsettings.json (CORS):
cd Aplicación; dotnet FarmeORT.WebApi.dll --urls http://localhost:5193
# o, desde fuentes, en la raíz del repo:
dotnet run --project src/FarmeORT.WebApi --launch-profile http
```

En SSMS: **Consulta → Modo SQLCMD** y `:setvar DatabaseName "FarmeORT"` antes de ejecutar el archivo. Los scripts son UTF-8 con BOM; `-f 65001` conserva los acentos. El seed se inserta en una transacción.

Para desplegar en IIS, ver [Instalación en IIS](#instalación-en-iis-defensa-dos-máquinas) más arriba.

## Usuarios de demostración

Personas creíbles para la demo al cliente (OD2-147): el guion del video está en [`docs/guion-demo.md`](../docs/guion-demo.md).

| ID | Email | Rol | Contraseña | Nombre | Nickname |
|---|---|---|---|---|---|
| 1 | admin@farmeort.local | Administrator | `AdminPassword#123` | Lucía Herrera | LuciaHerrera |
| 2 | organizador@farmeort.local | Organizer | `OrganizerPassword#123` | Martín Pereira | MartinPereira |
| 3 | sofia@farmeort.local | Organizer | `OrganizerPassword#123` | Sofía Méndez | SofiMendez |
| 4 | valentina@farmeort.local | Player | `PlayerPassword#123` | Valentina Suárez | ValeAura |
| 5–17 | joaquin, camila, santiago, florencia, mateo, agustina, nicolas, martina, facundo, julieta, diego, lucas, paula `@farmeort.local` | Player | `PlayerPassword#123` | — | JoacoFlow, CamiStare, SantiSixSeven, FlorTralalero, MateoBeat, AguMoonwalk, NicoGriddy, MartuVibes, FacuBeatbox, JuliChill, DiegoRayo, LucasCroco, PauGroove |
| 18 | bruno@farmeort.local | Player | `PlayerPassword#123` | Bruno Cabrera | BrunoCabrera (sin torneos: se puede eliminar) |

`admin@` y `organizador@` son los emails que crea `AdministratorBootstrap` si faltan; sobre esta base los encuentra y no duplica nada. Son credenciales públicas de prueba. En la base solo se almacenan hashes compatibles con ASP.NET Identity V3, con salt independiente por usuario. `POST /sessions` recibe `email` y `password`; enviar el token devuelto en `Authorization: <token>`, sin prefijo `Bearer`.

## Escenarios incluidos

Fechas y horas se calculan al restaurar (UTC): los torneos abiertos siguen siendo futuros y los en curso empezaron uno a seis días antes. El generador juega la historia en orden de fecha con el mismo emparejamiento (`EloPairingStrategy`) y la misma fórmula de ELO que la API, y comprueba al generar las reglas de cada turno (repertorio, sin repetir, obligatorias): el ELO de cada jugador es el que resulta de sus batallas.

**Reglas de ELO:** 1 `Estándar` (K = 32, la carga la migración), 2 `Competitivo` (K = 40) y 3 `Exhibición` (K = 0).

**Skills:** 13. Activas: 1 `SIXSEVEN` Six-Seven, 2 `AURASTARE` Aura Farming Stare, 3 `TRALALERO` Tralalero Tralala, 4 `MOONWALK` Moonwalk, 7 `GRIDDY` Griddy, 8 `BEATBOX` Beatbox de batalla, 9 `RICKROLL` Rickroll, 10 `CHILLGUY` Chill Guy, y 11 `BOMBARDIRO`, 12 `TUNGSAHUR` y 13 `MEWING`, que entraron por el importador JSON. Inactivas: 5 `HARLEMSHAKE` y 6 `DABBING`. Cada jugador declaró entre 3 y 8 skills con niveles 1–5 (92 declaraciones); FlorTralalero y JoacoFlow conservan Harlem Shake, declarada antes de que se desactivara. Los jugadores 8 a 11 tienen las skills 1–4, que usa la carpeta `Demo video` de Postman.

**Torneos.** Organizador 2 = MartinPereira, 3 = SofiMendez.

| ID | Código | Nombre | Estado | Regla | Org. | Cupo | Obligatorias | Qué muestra |
|---|---|---|---|---|---|---|---|---|
| 1 | `GRANFINAL26` | Gran Final de Aura 2026 | Finished | Estándar | 3 | 8/8 | AURASTARE | Tres rondas completas; campeona CamiStare. El cuadro gráfico entero. |
| 2 | `SOLIDARIA26` | Exhibición Solidaria | Finished | Exhibición | 2 | 4/4 | — | K = 0: campeona JuliChill, nadie cambió de ELO pero cuentan victorias y derrotas. |
| 3 | `COSTAAZUL` | Copa Costa Azul | Cancelled | Competitivo | 2 | 4/4 | TRALALERO | Cancelado en la ronda 1 (batallas 11 y 12 Canceladas); antes cambió de regla Estándar → Competitivo. El anónimo no lo ve. |
| 4 | `COPADELSUR` | Copa del Sur | Suspended | Estándar | 2 | 4/4 | — | Motivo: «Corte de luz en la sede; se retoma cuando vuelva la energía». Batallas 13 y 14 Pendientes; lanzar da 409 `TournamentSuspended` con el motivo. |
| 5 | `DESAFIO26` | Desafío de Campeones | InProgress | Competitivo | 2 | 4/4 | MOONWALK | Ronda 1 fallada con K = 40; la final (batalla 19, AguMoonwalk contra FlorTralalero) En arbitraje, lista para fallar y finalizar. |
| 6 | `LIGAJUEVES` | Liga de los Jueves | InProgress | Estándar | 2 | 4/4 | SIXSEVEN, AURASTARE | Batalla 17: a ValeAura le quedan dos turnos y las dos obligatorias. Batalla 18 a medio jugar. |
| 7 | `ANIVERSARIO` | Torneo Aniversario FarmeORT | InProgress | Estándar | 2 | 8/8 | SIXSEVEN | Ronda 1: batallas 20 y 23 Finished, 22 (MartuVibes contra PauGroove) En arbitraje y 21 (NicoGriddy contra ValeAura) con 7 turnos: el octavo la pasa a En arbitraje. |
| 8 | `TALENTOS26` | Copa Nuevos Talentos | Open | Estándar | 2 | 7/8 | SIXSEVEN, AURASTARE | Falta un jugador: el que se registra en la demo completa el cupo y se genera la ronda 1. |
| 9 | `NOCTURNA26` | Liga Nocturna | Open | Estándar | 2 | 5/8 | — | Para asociar obligatorias (nadie más que ValeAura tiene Griddy; todos tienen Tralalero) y para el rechazo por cupo incompleto. |
| 10 | `RELAMPAGO` | Copa Relámpago | Open | Competitivo | 3 | 4/4 | — | Cupo completo: inscribirse da 409 `TournamentCapacityReached`. |

**Ranking al restaurar:** CamiStare 1261, AguMoonwalk 1234, DiegoRayo 1216, FlorTralalero 1205; NicoGriddy, MartuVibes, FacuBeatbox, LucasCroco, PauGroove y BrunoCabrera 1200; ValeAura y JuliChill 1184, SantiSixSeven 1179, JoacoFlow 1171 y MateoBeat 1166.

**Indicador de turno** (`GET /players/me/battles`, solo torneos En curso):

| Jugador | Le toca en | Rival |
|---|---|---|
| ValeAura | batalla 17 de `LIGAJUEVES` (turno 6, solo obligatorias) y batalla 21 de `ANIVERSARIO` (turno 8) | MartuVibes y NicoGriddy |
| JuliChill | batalla 18 de `LIGAJUEVES` (turno 3) | LucasCroco |

La batalla 14 de `COPADELSUR` también le toca a ValeAura, pero el torneo está Suspendido y no aparece. La 13 le toca a FacuBeatbox, en el mismo torneo.

**Auditoría:** 44 registros con los mismos textos que generan los servicios. Skills: alta de las diez primeras, importación de las tres últimas con el importador `JSON`, cambio de dificultad de MOONWALK y baja de HARLEMSHAKE y DABBING, todo de LuciaHerrera. Torneos: alta de los diez (LuciaHerrera), skills obligatorias y paso a En curso (organizador dueño), cambio de regla de `COSTAAZUL`, suspensión de `COPADELSUR` con su motivo, finales de `GRANFINAL26` y `SOLIDARIA26` y cancelación de `COSTAAZUL`. Se consultan como Administrador con `GET /audit-logs?entityName=Tournament&entityId=4&from=…&to=…` (fechas locales ISO 8601, por ejemplo `2026-09-01T00:00:00`); los registros van de 120 días antes de restaurar hasta el día anterior.

## Postman

Con la API levantada sobre la base con datos (`cargar-con-datos.cmd`), en Postman ejecutar **toda** la colección en orden con el Runner, o desde la raíz del repo:

```powershell
npx --yes newman run 'Datos/postman/FarmeORT API.postman_collection.json' -e Datos/postman/FarmeORT.postman_environment.json
```

Sobre la base vacía hay que saltear la primera carpeta, `Demo video (OD2-48)`, que usa las skills y los jugadores de la base con datos: en el Runner se desmarca, y con newman se pasa un `--folder` por cada una de las otras carpetas.

Los POST y PUT de torneos incluyen `eloRuleId`, obligatorio y positivo. La carpeta `battles` crea su propia regla K = 48, resuelve una batalla con variación ±24, cambia K a 0 durante el torneo y comprueba que la siguiente conserva ambos ELO pero cuenta victoria/derrota; también verifica que el primer fallo conserva su historia. Los rechazos por regla faltante, nula, no positiva, de tipo incorrecto e inexistente están en `tournaments`.

Las carpetas preparan sus propios usuarios, códigos y tokens: no editar IDs ni tokens a mano. Se puede repetir sin recargar la base. Para otro puerto: `--env-var baseUrl=http://localhost:5198/api/v1`.

La carpeta `player-turn-battles (OD2-130)` se ejecuta completa e independientemente. Prepara cinco jugadores (uno sin torneos), cuatro skills y dos torneos mediante endpoints. Comprueba turnos propios entre torneos, rival/ajenos, representación/orden/caché, variantes de query y precedencia 401/403; lanza hasta InArbitration y verifica la siguiente consulta de ambos jugadores. Incluye fallo y cancelación usando sus contratos existentes y cierra las sesiones creadas. No usa SQL para fabricar estados. La suspensión y la reanudación no se verifican en esa carpeta.

Verificación local del 13/11/2026: Newman 6.2.3 contra API Release `22b2644`, SQL Server Express en base aislada `FarmeORT_QA130_20261113`: **89 solicitudes, 206 aserciones, cero fallos**. Ejecutar solo esta carpeta con `--folder 'player-turn-battles (OD2-130)'`; no necesita los datos del Demo video.

La primera carpeta, `Demo video (OD2-48)`, es el recorrido corto del video: 45 pasos numerados que van del login al ranking, con al menos dos rechazos de cada funcionalidad `*`. Necesita la base con datos (usa las skills 1–4 y los jugadores 8 a 11: `florencia`, `mateo`, `agustina` y `nicolas`). Es la regresión de la API; el video del Ob2 se graba desde el front con `docs/guion-demo.md`.

La carpeta `skill-importers` usa el primer importador que encuentra (`JSON`, si están los dos). La importación completa se saltea salvo que se pase la ruta del archivo de ejemplo: `--env-var importSourcePath=C:/<repo>/Datos/importacion/skills.json`.

## Importar skills

Los importadores `JSON` y `XML` son plugins: la API no los referencia y los carga desde `Plugins/`, junto a su dll. Al compilar la solución (`dotnet build FarmeORT.slnx -c Release`) cada importador copia su dll a `src/FarmeORT.WebApi/bin/Release/net10.0/Plugins/`, y `dotnet publish src/FarmeORT.WebApi -c Release -o <carpeta>`, con o sin `-r win-x64`, copia esa carpeta a `<carpeta>/Plugins/`. Si el publish avisa que no hay importadores, falta compilar la solución en esa configuración. Copiar una dll a `Plugins/` con la API corriendo alcanza para que aparezca en el menú.

El parámetro `path` es la **ruta absoluta del archivo en el servidor** (por ejemplo `C:\<repo>\Datos\importacion\skills.xml`). Cada archivo de ejemplo trae cuatro skills válidas, siete inválidas (código corto, código con símbolos, sin nombre, descripción corta, categoría inexistente y dos dificultades fuera de regla) y dos duplicadas: una repite un código del mismo archivo y la otra (`sixseven` en JSON, `aurastare` en XML) repite una skill de la base con datos. Sobre la base vacía esa última entra. Los códigos válidos de un archivo no chocan con los del otro, así que se pueden importar los dos.

## Regenerar los scripts SQL

```powershell
node Datos/sql/generar-scripts.cjs
```

Ejecuta `dotnet ef migrations script`, agrega la creación protegida de la base y arma el script con datos con el mismo esquema más el seed. Requiere las herramientas de EF y genera salts nuevos cada vez. Regenerar después de cambiar migraciones y volver a correr la colección completa.

El seed se arma antes de tocar los scripts. Si un dato rompe una regla, el generador falla con el motivo y no escribe nada: cupo, obligatorias declaradas, repertorio, skill repetida, obligatoria pendiente o turno esperado. Al terminar imprime el ELO final, las batallas pendientes con el turno y los totales.

## Validación de OD2-147 — 17/11/2026 (seed de la demo)

- Scripts regenerados sobre `develop` (`6834488`). El esquema no cambia; solo cambia el seed.
- Instalación en una base nueva de SQL Server Express:
  - 3 reglas, 18 usuarios, 13 skills y 92 declaraciones;
  - 10 torneos, 52 inscripciones y 11 rondas;
  - 23 batallas con 46 participantes y 147 turnos;
  - 44 registros de auditoría.
- API sobre la base con datos:
  - login de los 18 usuarios;
  - `GET` del detalle de los 10 torneos y de las 23 batallas con 200;
  - el anónimo ve 9 torneos, sin el Cancelado;
  - el ranking y el indicador de turno devuelven exactamente las tablas de arriba.
- Ensayo completo del guion (`docs/guion-demo.md`) contra la API publicada en IIS: cada paso responde lo esperado, con el mensaje que la SPA muestra en su alerta. En la SPA se recorrieron el registro, el inicio con el indicador de turno, el panel de lanzar y el cuadro del torneo.
- Newman:
  - colección completa sobre la base con datos: **765 solicitudes / 2015 aserciones / 0 fallas**;
  - carpeta `tournaments` sobre la base vacía: **108 / 318 / 0**.

## Historial de validaciones

Validaciones de versiones anteriores de los scripts, de la más reciente a la más vieja. Sus cantidades y códigos (11 usuarios, hasta 7 torneos, `COPA05`) son de los datos de prueba de entonces, no de los actuales, y «la tabla de arriba» es la de aquella versión de esta guía. La validación vigente es la de OD2-147.

### Validación de OD2-144 — 16/11/2026

- Scripts regenerados sobre `develop` (`84a3bb5`) con las 16 migraciones; el esquema es el mismo de OD2-152 y solo cambia el seed.
- Ambos scripts se instalaron en bases nuevas de SQL Server Express. La vacía tiene la regla 1 y las tablas de negocio vacías, sin usuarios hasta que arranca la API. La con datos tiene 3 reglas, 11 usuarios, 6 skills, 32 declaraciones, 7 torneos, 36 inscripciones, 7 rondas, 15 batallas, 30 participantes, 66 turnos y 31 registros de auditoría.
- API Release sobre la base con datos: login de los 11 usuarios; `GET` de los 7 torneos y las 15 batallas con 200 (EF vuelve a validar cada fila al leerla); el anónimo ve 6 torneos, sin el Cancelado; el indicador de turno devuelve exactamente la tabla de arriba; lanzar en `COPA05` da 409 `TournamentSuspended` con el motivo; la auditoría por entidad devuelve los textos esperados; acentos conservados.
- Newman, colección completa sobre la base con datos y con la colección de OD2-161 (fechas en hora local): **764 solicitudes / 2013 aserciones / 0 fallas**, corrida a las 22:05. Antes de OD2-161 fallaba el paso 11 de `Demo video` entre las 21:00 y las 24:00: la colección mandaba la fecha UTC y la API la valida contra la local. Sobre la base vacía, todas las carpetas menos `Demo video`: 0 fallas.
- `cargar-con-datos.cmd`, `cargar-vacia.cmd` y de nuevo `cargar-con-datos.cmd` sobre una base de prueba (`DB` y `SIN_CONFIRMAR=1`): 11, 0 y 11 usuarios. Ejecutar el script sobre una base existente se rechaza sin modificarla.

### Actualización de OD2-152 — 14/11/2026

Ambos scripts incluyen `AddTournamentSuspensionReason` y `AddAuditLogEntityRangeIndex`, que crea el índice no único `(EntityType, EntityId, OccurredAt)` de AuditLogs. El seed de demostración se conserva; las auditorías sintéticas de rendimiento permanecen exclusivamente en QA. El script con datos se instaló en una base nueva y la colección completa terminó con **757 solicitudes / 1993 aserciones / 0 fallos**.

### Validación de OD2-102 — 06/11/2026

- Ambos scripts definitivos se instalaron en bases nuevas e independientes de SQL Server Express con la receta de arriba, sin añadir sqlcmd -I. El encabezado fija QUOTED_IDENTIFIER ON, necesario para el índice filtrado de inscripciones aceptadas.
- La base vacía conserva las tablas de negocio vacías antes de iniciar la API y contiene la regla 1 precargada. La relación de torneo a regla es NOT NULL, tiene clave foránea y no deja un default implícito.
- La base con datos mantiene los 11 usuarios, seis skills, 32 declaraciones, dos torneos referenciando la regla 1, 16 inscripciones, una ronda, cuatro batallas, ocho participantes y 32 turnos. Los resultados históricos 1216/1184 se conservan.
- La actualización desde el esquema anterior rellena la FK de los torneos existentes y conserva exactamente las 12 tablas de datos previos, incluido el nombre/K editados de la regla 1. El backfill usa SQL dinámico para poder ejecutarse también en el script por batches que genera EF.

- Newman contra la API local de OD2-102 y la base vacía recién instalada: las diez carpetas excepto Demo video completaron **553 requests y 1492 assertions, cero fallos**. La demo depende del seed del Ob1 y se excluyó de esta corrida.

### Validación realizada el 08/10/2026

- Restauración de ambos scripts desde cero en bases independientes de SQL Server Express: correcta, con ocho migraciones aplicadas. La base vacía mantiene cero usuarios antes del arranque de la API.
- Seed: 11 usuarios, seis skills (dos inactivas), 32 declaraciones, dos torneos, 16 inscripciones, una ronda, cuatro batallas, ocho participantes y 32 turnos.
- Login HTTP de los 11 usuarios: 200. Lectura del torneo con ronda, ganadores y eliminados: correcta. Acentos UTF-8 conservados.
- Newman, colección completa sobre el seed restaurado: **557 requests y 1.242 assertions, cero fallos, sin requests omitidos**, contra la API publicada de `Aplicación/`. Se usó el environment entregado, cambiando únicamente el puerto a 5199 para no interferir con otra API local. El log local está en `Datos/validacion-newman.log` (ignorado por Git).
- Reejecución sobre una base existente: rechazada antes de modificarla; la base vacía conservó cero usuarios y ocho migraciones.
- `cargar-vacia.cmd`, `cargar-con-datos.cmd` y de nuevo `cargar-vacia.cmd` sobre la misma base: 0, 11 y 0 usuarios, con ocho migraciones. Responder N a la confirmación no toca la base. `levantar-api.cmd` sobre la base con datos y la carpeta demo de Postman: 0 fallos.
