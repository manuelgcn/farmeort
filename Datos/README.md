# Instalación y datos de prueba — OD2-45

## Requisitos

SQL Server 2016 o superior (compatibilidad 130 o superior para las consultas JSON de EF), `sqlcmd` y ASP.NET Core Runtime 10 para ejecutar la API publicada. Para compilar desde fuentes: SDK .NET 10. Para Newman: Node.js y npm. Los comandos siguientes usan PowerShell desde la raíz del repositorio y autenticación integrada de Windows.

## Crear la base desde cero

Elegir **uno** de los scripts. Ambos crean una base nueva y aplican todas las migraciones; `FarmeORT-datos.sql` incluye además el seed. No ejecutar uno después del otro sobre la misma base. Si el nombre ya existe, el script se detiene sin borrarla ni modificarla. Se necesita permiso para crear bases. Usar un nombre simple de letras, números y guiones bajos en `DatabaseName`.

```powershell
# Opción recomendada: esquema y datos de demostración.
sqlcmd -S '.\SQLEXPRESS' -E -C -b -f 65001 -v DatabaseName=FarmeORT -i Datos/FarmeORT-datos.sql

# Alternativa: solamente esquema vacío, en otra base.
sqlcmd -S '.\SQLEXPRESS' -E -C -b -f 65001 -v DatabaseName=FarmeORTVacia -i Datos/FarmeORT-vacia.sql
```

Sustituir la instancia si corresponde, por ejemplo `(localdb)\MSSQLLocalDB`. En SSMS activar **Consulta → Modo SQLCMD** y definir `:setvar DatabaseName "FarmeORT"` antes de ejecutar el archivo. Los archivos son UTF-8 con BOM; `-f 65001` conserva los acentos. `-b` y `:On Error exit` detienen la ejecución ante errores. El seed se inserta en una transacción. No son scripts de actualización de una base existente; las actualizaciones se realizan con las migraciones de EF.

## Levantar la API

La variable de entorno evita editar `appsettings.json`:

```powershell
$env:ConnectionStrings__FarmeORT='Server=.\SQLEXPRESS;Database=FarmeORT;Trusted_Connection=True;TrustServerCertificate=True'

# Desde fuentes:
dotnet run --project src/FarmeORT.WebApi --launch-profile http

# O bien, desde el directorio Aplicación/ de la entrega publicada:
dotnet FarmeORT.WebApi.dll --urls http://localhost:5193
```

Ejecutar solo una de las alternativas. Base de la API: `http://localhost:5193/api/v1`. `Aplicación/` es la publicación de la entrega y se regenera con `dotnet publish src/FarmeORT.WebApi -c Release -r win-x64 --self-contained false -p:DebugType=none -o Aplicación`. Ya trae el `web.config` sin WebDAV (IIS no bloquea PUT ni DELETE) y no incluye `appsettings.Development.json`.

En IIS: instalar el ASP.NET Core Hosting Bundle 10, copiar `Aplicación/` a `C:\inetpub\wwwroot`, crear el sitio con un application pool en **Sin código administrado** y dar acceso a la base al login `IIS APPPOOL\<pool>`. La connection string de `Aplicación/appsettings.json` apunta a `.\SQLEXPRESS` y a la base `FarmeORT`; si el motor o el nombre de la base son otros, editar ese archivo.

La base vacía no contiene usuarios hasta iniciar la API: el bootstrap crea el administrador y el primer organizador. Sobre la base con datos, conserva esas identidades sin duplicarlas. Las sesiones se crean al iniciar sesión; el SQL no incluye tokens.

## Usuarios de demostración

| ID | Email | Rol | Contraseña |
|---|---|---|---|
| 1 | admin@farmeort.local | Administrator | `AdminPassword#123` |
| 2 | organizador@farmeort.local | Organizer | `OrganizerPassword#123` |
| 3 | organizador2@farmeort.local | Organizer | `OrganizerPassword#123` |
| 4–11 | jugador1@farmeort.local … jugador8@farmeort.local | Player | `PlayerPassword#123` |

Son credenciales públicas de prueba. En la base solo se almacenan hashes compatibles con ASP.NET Identity V3, con salt independiente por usuario. `POST /sessions` recibe `email` y `password`; enviar el token devuelto en `Authorization: <token>`, sin prefijo `Bearer`.

## Escenarios incluidos

- Skills 1–4 (`AURA01`–`AURA04`) activas: Gestual, Vocal, Baile y Meme. Skills 5–6 inactivas.
- Ocho jugadores, cada uno con las cuatro skills activas declaradas: 32 entradas de repertorio, niveles 2–5 y fecha diez días anterior a la restauración.
- Torneo 1, `COPA01`: `Open`, organizador 2, cupo 8, ocho inscripciones aceptadas y obligatorias `[1,2]`. Comienza siete días después de restaurar.
- Torneo 2, `COPA02`: `InProgress`, organizador 3, cupo 8, ocho inscripciones originales y obligatorias `[1,2]`. Comienza el día anterior a restaurar. Tiene la ronda 1 con cuatro batallas, todas con ocho turnos alternados y cuatro skills distintas por jugador.
- Batallas 1 y 2: `Finished`. Ganadores: jugadores 1 y 3 (IDs 4 y 6), ELO 1216; perdedores: jugadores 2 y 4 (IDs 5 y 7), ELO 1184 e inscripción eliminada únicamente en `COPA02`. ELO previo 1200; cambio ±16 según K=32.
- Batallas 3 y 4: `InArbitration`, sin ganador, comentario ni fecha de fallo. Los otros cuatro jugadores mantienen ELO 1200. El segundo organizador puede fallarlas y luego generar la próxima ronda.

La primera ronda está jugada pero tiene dos fallos pendientes: aún no se puede generar la segunda. Fechas y horas se calculan al restaurar (UTC), por lo que el ejemplo abierto sigue siendo futuro. Consultas iniciales: `GET /tournaments/1`, `GET /tournaments/2`; las consultas autenticadas de batallas usan las credenciales del participante o del organizador correspondiente.

## Colección completa

Con la API iniciada, ejecutar desde la raíz del repositorio:

```powershell
npx --yes newman run 'Datos/FarmeORT API.postman_collection.json' -e Datos/FarmeORT.postman_environment.json
```

En Postman importar ambos JSON, seleccionar `FarmeORT local` y ejecutar **toda** la colección en orden. El environment ya trae `baseUrl` y las carpetas preparan sus identidades, códigos y tokens. No editar IDs ni tokens manualmente. La colección agrega sus propios datos; para volver al escenario inicial restaurar en otra base nueva. Para un puerto alternativo agregar a Newman `--env-var baseUrl=http://localhost:5198/api/v1`.

La primera carpeta, `Demo video (OD2-48)`, es el recorrido corto del video: 45 pasos numerados que van del login al ranking, con al menos dos rechazos de cada funcionalidad `*`. Necesita el seed de `FarmeORT-datos.sql` (usa las skills 1–4 y los jugadores `jugador5`–`jugador8`) y se puede repetir sobre la misma base. Para dejar todo listo con un doble clic está `Datos/levantar-api-demo.cmd`: borra y vuelve a cargar la base `FarmeORTVideo` (nunca toca `FarmeORT`) y levanta la API publicada en `http://localhost:5193`.

## Regeneración

```powershell
node Datos/generar-scripts.cjs
```

El generador ejecuta `dotnet ef migrations script`, añade la creación protegida de la base y construye el segundo archivo con el mismo esquema más el seed. Requiere las herramientas EF del proyecto y genera nuevos salts cada vez. Regenerar después de cambiar migraciones y repetir la restauración y la colección completa. No modifica entidades ni agrega un seed automático al arranque.

## Validación realizada el 08/10/2026

- Restauración de ambos scripts desde cero en bases independientes de SQL Server Express: correcta, con ocho migraciones aplicadas. La base vacía mantiene cero usuarios antes del arranque de la API.
- Seed: 11 usuarios, seis skills (dos inactivas), 32 declaraciones, dos torneos, 16 inscripciones, una ronda, cuatro batallas, ocho participantes y 32 turnos.
- Login HTTP de los 11 usuarios: 200. Lectura del torneo con ronda, ganadores y eliminados: correcta. Acentos UTF-8 conservados.
- Newman, colección completa sobre el seed restaurado: **557 requests y 1.242 assertions, cero fallos, sin requests omitidos**, contra la API publicada de `Aplicación/`. Se usó el environment entregado, cambiando únicamente el puerto a 5199 para no interferir con otra API local. El log local está en `Datos/validacion-newman.log` (ignorado por Git).
- Reejecución sobre una base existente: rechazada antes de modificarla; la base vacía conservó cero usuarios y ocho migraciones.

Pendiente para el criterio de aceptación de Jira: que otro integrante repita la instalación y la colección en su propia máquina. Esta validación local no sustituye esa comprobación independiente.
