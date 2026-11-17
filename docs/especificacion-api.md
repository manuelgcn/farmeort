**Universidad ORT Uruguay**

Facultad de Ingeniería

**FarmeORT: Batallas de Aura**

Evidencia del diseño y especificación de la API

Obligatorio 1 — Diseño de Aplicaciones 2

Manuel García Conde Neira — Nº 255503

[COMPLETAR: Integrante 2] — Nº [COMPLETAR]

[COMPLETAR: Integrante 3] — Nº [COMPLETAR]

Docentes: [COMPLETAR]

Repositorio: https://github.com/IngSoft-DA2/255503-302873-308985

2026

## Declaración de autoría

Nosotros, Manuel García Conde Neira, **[COMPLETAR: Integrante 2]** y **[COMPLETAR: Integrante 3]**, declaramos que el trabajo que se presenta en esta obra es de nuestra propia mano. Podemos asegurar que:

- La obra fue producida en su totalidad por nosotros;
- Ninguna parte de este trabajo ha sido publicada en forma de libro, artículo o cualquier otro medio;
- En todo momento hemos citado nuestras fuentes, dando crédito a los autores originales;
- Este trabajo no ha sido presentado en la Universidad ORT Uruguay ni en ninguna otra institución como parte de la evaluación de ningún curso;
- Hemos respetado las normas de ética y las buenas prácticas de la disciplina.

**[COMPLETAR: cotejar con el texto vigente del Documento 302. Firmas y fecha.]**

Montevideo, **[COMPLETAR: fecha]**

## Abstract

**[COMPLETAR al final, ≤ 400 palabras. Borrador:]** Este documento especifica el contrato HTTP de la API REST de FarmeORT, sistema de gestión de torneos de batallas de aura desarrollado para el Obligatorio 1 de Diseño de Aplicaciones 2. La API está implementada en ASP.NET Core 10 con EF Core 10 sobre SQL Server Express 2025, expone sus recursos bajo /api/v1 e intercambia JSON. La autenticación usa un token opaco emitido al iniciar sesión y enviado en el header Authorization; la autorización distingue los roles jugador, organizador y administrador. Se describen los criterios REST aplicados, el mecanismo de autenticación, la política de códigos de retorno y, para cada recurso, sus endpoints, parámetros, headers y respuestas. La colección Postman que ejercita cada endpoint se entrega en la carpeta Datos del repositorio.

## Índice

**[COMPLETAR: en Word, clic derecho sobre el índice → Actualizar campos → toda la tabla, antes de exportar el PDF.]**

## 1. Introducción y criterios REST

### 1.1 Alcance y URL base

Este documento especifica el contrato HTTP de la API de FarmeORT (primera entrega, sin frontend): recursos, endpoints, parámetros, headers, códigos de retorno y autenticación. El diseño interno se documenta en "Descripción del diseño". Las funcionalidades se referencian con la numeración de la letra (1.1–1.10 jugador, 2.1–2.6 organizador/administrador).

URL base: https://{host}:{port}/api/v1 (en Postman, {{baseUrl}}). La versión va en la URI porque es la opción más visible para el cliente y la que recomiendan las guías de la industria [2], [4]; un cambio incompatible se publicaría como /api/v2.

Convenciones: JSON en request y response (Content-Type: application/json); propiedades en camelCase; rutas en minúscula, sustantivos en plural, palabras separadas con guion; identificadores enteros autonuméricos en la URI; fechas ISO 8601 (2026-10-08, 2026-10-08T21:00:00); enumeraciones como string con los nombres del dominio (roles Player | Organizer | Administrator; torneo Open | InProgress | Finished | Cancelled; inscripción Accepted | Cancelled | Eliminated; batalla Pending | InArbitration | Finished | Cancelled; categorías Gestual | Vocal | Baile | Meme). Los marcadores **[COMPLETAR ...]** y **[PENDIENTE ...]** señalan contenido faltante y decisiones no cerradas; ninguno puede quedar en la versión entregada.

### 1.2 Restricciones REST y cómo se cumplen

REST es un estilo arquitectónico definido por un conjunto de restricciones [1]. La Tabla 1-1 muestra la evidencia concreta de cada una en esta API.

**Tabla 1-1.** Restricciones REST y su cumplimiento en FarmeORT

| **Restricción** | **Cómo se cumple en FarmeORT** |
|---|---|
| Cliente-servidor | La API no conoce la interfaz de usuario: la colección Postman de esta entrega y el frontend de la segunda consumen el mismo contrato. |
| Sin estado | Cada request lleva el token en Authorization y el servidor lo resuelve contra la tabla de sesiones en cada llamada; no hay sesión de ASP.NET ni cookies (cap. 2). |
| Cacheable | En esta entrega no se implementa caching. Los GET públicos de torneos (GET /tournaments y GET /tournaments/{id}) se marcan explícitamente como no cacheables con `Cache-Control: no-store`: la respuesta depende de quién pregunta (el anónimo no ve torneos Cancelled), así que un caché compartido podría servirle a un anónimo lo que vio un usuario autenticado, y además cambia con cada inscripción o batalla (3.6; bitácora, 1.3). Se descartó un `max-age` corto con `Vary: Authorization`. |
| Interfaz uniforme | Recursos identificados por URI, representaciones JSON y mensajes autodescriptivos (método HTTP, código de estado y Content-Type). Las creaciones devuelven 201 Created; algunos endpoints incluyen Location para identificar el recurso creado. |
| Sistema en capas | Kestrel/IIS → filtros (autenticación, excepciones) → controllers → lógica → datos; el cliente no distingue si hay un intermediario. |
| Código bajo demanda | No aplica: la API no envía código ejecutable al cliente (restricción opcional). |

### 1.3 Buenas prácticas de diseño de endpoints

Se siguen las prácticas de la Clase 1 [6] y de Microsoft [2]: **sustantivos en plural, sin verbos en la URI** (/tournaments, nunca /getTournaments); **anidamiento máximo de dos niveles** (las batallas van en /battles?tournamentId= y no en /tournaments/{id}/rounds/{n}/battles); **filtros y parámetros opcionales en la query string** (/tournaments?status=Open&name=aura); **verbos HTTP con su semántica**: GET lectura, POST creación y acciones no idempotentes, PUT actualización de los atributos editables del recurso, PATCH actualización parcial sobre un atributo individual (como la habilitación o inhabilitación de una habilidad, véase 3.5), DELETE para la eliminación de recursos o sesiones. La repetición de un DELETE no garantiza el mismo código de respuesta: eliminar nuevamente un usuario ya dado de baja devuelve 404, mientras que repetir el logout con un token previamente revocado devuelve 401. Esto no contradice la idempotencia del método, porque el estado final del recurso no cambia; **manejo de errores** con la familia correcta y un cuerpo único (cap. 2); **acciones que no son CRUD como creación de un sub-recurso**: lanzar una skill es POST /battles/{id}/turns, fallar es POST /battles/{id}/verdict, generar ronda es POST /tournaments/{id}/rounds. No se implementan paginación ni respuestas parciales: los volúmenes son acotados y el detalle de torneo debe devolverse completo (1.3).

## 2. Autenticación, autorización y códigos de retorno

### 2.1 Mecanismo de autenticación

El login se modela como la creación de una sesión y el logout como su eliminación, utilizando rutas basadas en recursos en lugar de verbos:

- `POST /api/v1/sessions` recibe `{ "email", "password" }` y responde `200 OK` con `{ "token": "...", "user": { "id", "nickname", "role" } }`. Los datos del usuario le permiten al front armar el menú y los guards por rol sin otra llamada (2026-10-18). Las credenciales incorrectas producen 401 con el mensaje genérico «Credenciales inválidas.», sin revelar si el email existe.
- El token se envía en el header `Authorization: <token>`, directamente y sin prefijo `Bearer`. Un valor con ese prefijo no coincide con una sesión almacenada y produce 401.
- `DELETE /api/v1/sessions` responde `204 No Content` e invalida únicamente la sesión correspondiente al token utilizado.

**Token opaco.** Se genera mediante `RandomNumberGenerator`, utilizando 32 bytes aleatorios criptográficamente seguros, representados como 64 caracteres hexadecimales. No es un GUID ni un JWT. El servidor almacena el token asociado al usuario y lo consulta en cada solicitud autenticada.

Se eligió este mecanismo frente a JWT porque permite invalidar inmediatamente una sesión al cerrar sesión, sin listas adicionales de revocación. Cada login crea una sesión independiente; se permiten varias sesiones simultáneas por usuario y no existe expiración automática en esta entrega. Las sesiones se persisten mediante EF Core.

**Autorización.** `[AuthenticationFilter]` obtiene el token del header, resuelve la sesión y coloca el usuario autenticado en `HttpContext.Items`. Si el token falta o es inválido, responde 401. `[AuthorizationFilter]` comprueba que el usuario tenga alguno de los roles permitidos para el endpoint y responde 403 cuando no corresponde.

Ambos filtros son reutilizables y se ejecutan en el orden necesario para autenticar antes de autorizar. Las reglas sobre recursos concretos, como gestionar únicamente torneos propios o participar únicamente en batallas propias, se comprueban en la lógica de negocio y producen 403 cuando el recurso es ajeno.

**CORS (2026-10-18).** La SPA Angular se sirve desde otro origen, por lo que la API aplica una política CORS cuyos orígenes permitidos se leen de `Cors:AllowedOrigins` en `appsettings.json` (por defecto `http://localhost:4200`, el de `ng serve`). Se cambian sin recompilar, editando el archivo publicado o con las variables de entorno `Cors__AllowedOrigins__0`, `Cors__AllowedOrigins__1`, etc. Cada origen tiene que coincidir exactamente en esquema, host y puerto, sin barra final (`http://10.0.0.5:4200`, no `http://10.0.0.5:4200/`). La política admite cualquier método y header (el preflight de `Authorization` y `PATCH` incluido) y no habilita credenciales, porque el token viaja en un header y no en una cookie. Un origen no listado no recibe `Access-Control-Allow-Origin` y el navegador bloquea la respuesta.

**Almacenamiento de contraseñas (2026-10-07).** El contrato recibe `password` en texto plano; nunca recibe hashes. Alta y cambio validan primero con `PasswordPolicy` (15–25 caracteres, mayúscula, minúscula, dígito y puntuación o símbolo), sin recortar espacios ni normalizar. `IPasswordHasher` usa ASP.NET Core Identity y solo se persiste `User.PasswordHash` en `nvarchar(512) NOT NULL`. Login verifica el texto recibido contra el hash; no admite el hash como contraseña ni fallback a texto plano. En PUT de usuarios, `password` omitido o nulo conserva el hash exacto; vacío responde 400. Las respuestas nunca incluyen `password` ni `passwordHash`. El bootstrap usa el mismo servicio de alta.

### 2.2 Códigos de retorno

De las cinco familias de códigos de HTTP [5] la API usa tres. **1xx** no se usan: los emite el servidor HTTP, no la aplicación. **2xx**: 200 lecturas, PUT y acciones que devuelven estado; 201 creaciones; 204 bajas y acciones sin cuerpo. **3xx** no se usan: no hay recursos movidos ni redirecciones. **4xx**: 400, 401, 403, 404 y 409, la familia de todos los rechazos de la letra ("rechazada, indicando el motivo"). **5xx**: solo 500, para excepciones no previstas, nunca con detalle interno.

**Tabla 2-1.** Códigos de estado utilizados y regla de emisión

| **Código** | **Cuándo se emite en FarmeORT** | **Ejemplo** |
|---|---|---|
| 200 OK | Lecturas, modificaciones exitosas y operaciones que devuelven una representación o resultado, incluido el login. | GET /tournaments, POST /sessions, POST /battles/{id}/verdict |
| 201 Created | Creación de un recurso o sub-recurso, con representación en el cuerpo. Location solo en altas de usuarios, skills y torneos. | Sin Location: POST /players, /players/me/skills, /tournaments/{id}/registrations, /tournaments/{id}/rounds y /battles/{id}/turns. Con Location: POST /users, /skills y /tournaments. |
| 204 No Content | Baja o acción exitosa sin cuerpo. | DELETE /sessions |
| 400 Bad Request | Body ausente, vacío o mal formado; campos faltantes o de tipo incorrecto; validaciones del atributo en sí (largo, rango, formato); query params inválidos. | Contraseña de 10 caracteres; capacity: 10 |
| 401 Unauthorized | Sin header Authorization, token inexistente o inválido; login fallido. | Cualquier endpoint autenticado sin token |
| 403 Forbidden | Rol no habilitado, o recurso ajeno. | Jugador intenta fallar una batalla |
| 404 Not Found | El recurso de la ruta no existe (también en un segundo DELETE). | GET /battles/999 |
| 409 Conflict | Request válido que choca con el estado actual del sistema (regla de negocio); siempre con el motivo en message. | Cupo lleno, ya inscripto, torneo no Open, no es tu turno, skill inactiva, email duplicado |
| 500 Internal Server Error | Excepción no prevista; mensaje genérico, detalle en el log. | — |

**400 vs. 409.** 400 cuando el request está mal formado o un atributo viola una regla verificable mirando solo el request; 409 cuando el request es válido pero la operación no puede realizarse por el estado del sistema. Un 400 se corrige cambiando el request; un 409, cambiando el estado. Las excepciones de dominio (ValidationException 400, UnauthorizedException 401, ForbiddenException 403, NotFoundException 404, BusinessRuleException 409; cualquier otra 500) las traduce un único ExceptionFilter registrado en Program.cs; los controllers no tienen try/catch.

**Cuerpo de error**, único para toda la API: { "status": 409, "error": "SkillCodeAlreadyExists", "message": "Ya existe una skill con el código 'AURA01'.", "details": [] }. status repite el código HTTP; error es un código estable que el cliente puede interpretar por programa y sale del nombre de la excepción sin el sufijo Exception (Validation, Unauthorized, Forbidden, NotFound, SkillCodeAlreadyExists, SkillNotFound, …); message describe el motivo con los datos del caso, como exige la letra, y nunca contiene información interna; details lista las fallas puntuales cuando hay varias y en el resto de los casos va vacío. Lo generan dos piezas: el ExceptionFilter, para las excepciones de dominio, y la fábrica InvalidModelStateResponse, para los errores de binding (body vacío, JSON mal formado, tipos incorrectos). Esta última responde 400 con error = "Validation", un mensaje genérico y cada falla en details, en lugar del ValidationProblemDetails que ASP.NET Core devuelve por defecto. Única excepción: una ruta inexistente o un verbo no soportado responden 404 o 405 sin cuerpo, porque el pedido no llega a ningún controller.

### 2.3 Conflictos de persistencia concurrente (OD2-96)

Al guardar, el contexto de persistencia traduce los conflictos de versión a `ConcurrentModificationException` y las violaciones del índice único de inscripciones aceptadas a `PlayerAlreadyRegisteredException`. El filtro aplica el mapeo de `BusinessRuleException` a 409 descrito en 2.2.

Las escrituras que usan una versión obsoleta de `Tournament` o `User` responden **409 Conflict**, incluido un fallo que compite por el ELO de un jugador en otro torneo. El cuerpo es `{ "status": 409, "error": "ConcurrentModification", "message": "Los datos cambiaron mientras se procesaba la solicitud. Recargue los datos y vuelva a intentarlo.", "details": [] }`. El cliente debe volver a consultar y decidir si desea enviar otra operación. La API no reintenta ni recalcula silenciosamente.

Si dos inscripciones aceptadas del mismo jugador y torneo llegan al índice único de la base, el rechazo es **409 PlayerAlreadyRegistered**, con `message`: `El jugador ya tiene una inscripción aceptada en el torneo.` y `details: []`. Conserva el mismo código que el chequeo previo de inscripción duplicada; el mensaje de ese chequeo puede incluir el nickname.

El rechazo revierte los cambios de la operación: no confirma una inscripción adicional ni un veredicto, eliminación o cambio de ELO parcial. Se conservan los cambios de la operación competidora que sí se confirmó. La versión no se recibe como un nuevo campo del request: la protección coordina las lecturas y escrituras de cada operación del servidor.

La clasificación de unicidad es específica: SQL Server requiere error 2601/2627 y coincidencia exacta de tabla `dbo.Registrations` e índice `IX_Registrations_TournamentId_PlayerId`; SQLite requiere código 19/extendido 2067 y las columnas exactas `Registrations.TournamentId, Registrations.PlayerId`. Otra restricción, otro índice, una clave foránea o un fallo de conexión no se convierten genéricamente en 409: mantienen el 500 genérico y su diagnóstico solo queda en el log. No cambian las reglas 400/401/403/404.

Las pruebas HTTP relacionales fuerzan los intercalados de forma determinista. Los tests Postman validan el contrato de error y, cuando se recibe `ConcurrentModification`, comprueban su mensaje fijo y la ausencia de detalles internos. La ejecución secuencial de Newman no garantiza provocar esa carrera.

## 3. Recursos de la API

URIs relativas a /api/v1. Para cada recurso: Resource, Description y una tabla con, por endpoint, roles habilitados, headers, parámetros, body y responses para todos los códigos, más un ejemplo real de Postman. Toda respuesta con cuerpo lleva Content-Type: application/json; charset=utf-8; las respuestas 201 incluyen Location únicamente en la creación de usuarios, skills y torneos. Las respuestas de error usan el cuerpo de 2.2, por lo que solo se indica código y motivo; **401** significa "sin token o token inválido" y **500** "excepción no prevista".

### 3.1 Sesiones

**Resource:** /sessions — **Description:** Sesión de un usuario autenticado: se crea en el login y se elimina en el logout. El token es opaco, se persiste (entidad Session) y viaja en el header Authorization. Login y logout se modelan como POST y DELETE /sessions en vez de POST /login / POST /logout: el verbo queda en el método HTTP y la URI sigue siendo un sustantivo [2], [6].

**Tabla 3-1.** Recurso Sesiones: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **POST** /sessions — Inicia sesión y devuelve el token. **Roles:** Anónimo | |
| Headers: Content-Type: application/json<br>Body: { "email": string (obligatorio), "password": string (obligatorio) } | 200 OK Credenciales válidas. { "token": string, "user": { "id": int, "nickname": string, "role": "Player" \| "Organizer" \| "Administrator" } }<br>400 Body vacío, campos faltantes, nulos o con tipo incorrecto<br>401 Credenciales inválidas (email desconocido, contraseña incorrecta o hash almacenado inválido). Mensaje genérico «Credenciales inválidas.»<br>500 Error no previsto |
| **DELETE** /sessions — Cierra la sesión actual. **Roles:** cualquier usuario autenticado | |
| Headers: Authorization: token de sesión (sin Bearer)<br>Body: — | 204 No Content. Se invalida únicamente la sesión identificada por el token enviado; las demás sesiones del usuario permanecen activas. Sin cuerpo.<br>401 Token ausente, inválido o revocado. Repetir el logout con el mismo token devuelve 401, no 404.<br>500 Error no previsto |

**Ejemplo real (Postman, 2026-10-18).** Request: POST {{baseUrl}}/sessions, Content-Type: application/json, Body: { "email": "{{sessionEmail}}", "password": "{{sessionPassword}}" }.

Response: 200 OK, Body: { "token": "[OCULTO]", "user": { "id": 61, "nickname": "Sivs0rl5043", "role": "Player" } }.

Resultado: 4/4 tests de Postman correctos (newman, 2026-10-18). El token se ocultó por seguridad.

**Comportamiento de la sesión:** cada login exitoso crea una sesión independiente. El logout revoca únicamente el token enviado en el header `Authorization`, sin afectar las demás sesiones del usuario. Si se intenta reutilizar el token revocado, la API responde 401 Unauthorized con el error `Unauthorized` y el mensaje «La sesión es inválida.». El logout no tiene una restricción adicional de rol: cualquier usuario con una sesión válida puede cerrarla.


### 3.2 Jugadores (registro)

**Resource:** /players — **Description:** Auto-registro de un jugador: se crea con rol Player, ELO 1200 y repertorio vacío. Separado del mantenimiento de usuarios del administrador (/users): reglas distintas (rol fijo y ELO inicial vs. rol elegible) y autorización distinta (anónimo vs. administrador), sin condicionales por rol en un mismo endpoint.

**Tabla 3-2.** Recurso Jugadores (registro): endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **POST** /players — Registra un nuevo jugador. **Roles:** Anónimo | |
| Headers: Content-Type: application/json<br>Body (todos obligatorios):<br>- `name`: string de al menos un carácter, no vacío ni compuesto únicamente por espacios (la letra no establece máximo).<br>- `lastName`: string de 3–25 caracteres.<br>- `email`: string con formato de email válido, único sin distinguir mayúsculas.<br>- `nickname`: string de 3–20 caracteres alfanuméricos, único sin distinguir mayúsculas.<br>- `password`: string de 15–25 caracteres, con al menos una mayúscula, una minúscula, un dígito y un símbolo o signo de puntuación.<br>- `birthDate`: fecha ISO 8601, edad mínima de 13 años.<br>No se reciben `role` ni `elo`: el servicio asigna `Player` y ELO 1200. | **201 Created:** jugador registrado. Sin header Location. Body: { "id": int, "name": string, "lastName": string, "email": string, "nickname": string, "birthDate": DateTime, "elo": 1200 }.<br>**400 Bad Request:** campos faltantes, nulos o de tipo incorrecto; nombre vacío o solo espacios; longitudes, formatos o complejidad de contraseña inválidos; edad inferior a 13 años.<br>**409 Conflict:** `EmailAlreadyInUse` o `NicknameAlreadyInUse`. La unicidad también contempla usuarios dados de baja.<br>**500 Internal Server Error:** error no previsto.<br>La respuesta nunca incluye `role`, `password` ni `passwordHash`. |

**Ejemplo real (Postman, 2026-10-08).** Request: POST {{baseUrl}}/players con Content-Type: application/json.

Body: { "name": "Session", "lastName": "Tester", "email": "{{sessionEmail}}", "nickname": "{{sessionNickname}}", "password": "{{sessionPassword}}", "birthDate": "2000-01-01" }.

Response: **201 Created**. El JSON contiene `id: 3`, `name: "Session"`, `lastName: "Tester"`, `birthDate: "2000-01-01T00:00:00"` y `elo: 1200`, además de los valores generados de `email` y `nickname`.

Postman: **3/3 tests correctos**. No se exponen contraseña, hash ni rol.

### 3.3 Repertorio del jugador

**Resource:** /players/me/skills — **Description:** Skills declaradas por el jugador autenticado. Cada declaración (`PlayerSkill`) relaciona un jugador con una skill e incluye su nivel de dominio (`level`, entre 1 y 5) y la fecha de declaración (`declarationDate`). Esta fecha es proporcionada por el cliente, no generada automáticamente, y no puede ser futura. Se utiliza `/players/me/skills` en lugar de `/players/{id}/skills` porque la letra permite gestionar únicamente el repertorio propio; el jugador se identifica mediante su sesión y no por un id enviado por el cliente.

**Tabla 3-3.** Recurso Repertorio del jugador: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **GET** /players/me/skills — Consulta el repertorio propio. **Roles:** Jugador | |
| Headers: Authorization (token sin Bearer).<br>Body: — | **200 OK:** listado de declaraciones (puede estar vacío). [ { "skillId": int, "level": int, "declarationDate": "YYYY-MM-DD" } ]. Incluye declaraciones de skills que hayan sido desactivadas posteriormente.<br>**401:** token ausente o inválido.<br>**403:** el usuario no tiene rol Player.<br>**500:** error no previsto. |
| **POST** /players/me/skills — Declara una skill en el repertorio. **Roles:** Jugador | |
| Headers: Authorization, Content-Type: application/json.<br>Body: { "skillId": int, "level": int, "declarationDate": "YYYY-MM-DD" } (todos obligatorios).<br> `level`: entero entre 1 y 5.<br> `declarationDate`: fecha válida, no futura. | **201 Created:** declaración registrada. Body: { "skillId": int, "level": int, "declarationDate": "YYYY-MM-DD" }. No se emite header Location.<br>**400 Validation:** body inválido, campos faltantes/nulos, nivel fuera de 1–5 o fecha de declaración ausente, inválida o futura.<br>**401:** token ausente o inválido.<br>**403:** el usuario no tiene rol Player.<br>**404 SkillNotFound:** la skill indicada no existe.<br>**409 InactiveSkill:** la skill está inactiva.<br>**409 PlayerSkillAlreadyDeclared:** la skill ya fue declarada por el jugador.<br>**500:** error no previsto. |
| **DELETE** /players/me/skills/{skillId} — Quita una skill del repertorio propio. **Roles:** Jugador | |
| Headers: Authorization.<br>Path: skillId (int, obligatorio).<br>Body: — | **204 No Content:** declaración eliminada, sin cuerpo.<br>**401:** token ausente o inválido.<br>**403:** el usuario no tiene rol Player.<br>**404 PlayerSkillNotFound:** la skill no está declarada en el repertorio del jugador.<br>**409 PlayerSkillRemovalBlocked:** la skill es obligatoria en un torneo no finalizado ni cancelado en el que el jugador tiene una inscripción Accepted.<br>**500:** error no previsto. |

**Ejemplo real (Postman, 2026-10-08).** Request: POST {{baseUrl}}/players/me/skills, Headers: Authorization: token del jugador y Content-Type: application/json.

Body: { "skillId": 2, "level": 3, "declarationDate": "2026-10-01" }.

Response: **201 Created** { "skillId": 2, "level": 3, "declarationDate": "2026-10-01" }.

Resultado: **4/4 tests de Postman correctos**.

### 3.4 Usuarios (administración)

**Resource:** /users — **Description:** Mantenimiento de usuarios por parte del Administrador: creación, consulta, modificación y baja lógica. Se pueden crear usuarios con rol `Player`, `Organizer` o `Administrator`. Este recurso se mantiene separado del autorregistro público de jugadores (`/players`, sección 3.2).

Todos los endpoints requieren `Authorization` con un token válido de un usuario `Administrator`. Las respuestas de usuarios contienen `id`, `name`, `lastName`, `email`, `nickname`, `birthDate`, `role` y `elo`. Nunca incluyen contraseñas ni hashes.

Las consultas normales excluyen usuarios dados de baja. La unicidad de email y nickname no distingue mayúsculas y sigue considerando los datos de usuarios eliminados lógicamente.

**Tabla 3-4.** Recurso Usuarios (administración): endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **GET** /users — Consulta usuarios con filtros opcionales. **Roles:** Administrador | |
| Headers: Authorization.<br>Query: `name`, `lastName`, `nickname` (string, opcionales). Coincidencia parcial sin distinguir mayúsculas, combinando los filtros mediante AND. No se recortan espacios de los filtros. | **200 OK:** listado de usuarios (puede estar vacío). [ { "id": int, "name": string, "lastName": string, "email": string, "nickname": string, "birthDate": DateTime, "role": string, "elo": int } ]. No incluye usuarios con baja lógica.<br>**401:** token ausente o inválido.<br>**403:** el usuario no tiene rol Administrator.<br>**500:** error no previsto. |
| **GET** /users/{id} — Consulta un usuario por identificador. **Roles:** Administrador | |
| Headers: Authorization.<br>Path: `id` (int, obligatorio). | **200 OK:** representación del usuario.<br>**401:** token ausente o inválido.<br>**403:** el usuario no tiene rol Administrator.<br>**404 UserNotFound:** usuario inexistente o dado de baja.<br>**500:** error no previsto. |
| **POST** /users — Crea un usuario con el rol indicado. **Roles:** Administrador | |
| Headers: Authorization, Content-Type: application/json.<br>Body: { "name", "lastName", "email", "nickname", "password", "birthDate", "role" } (todos obligatorios).<br>Se aplican las reglas de datos personales y contraseña de la sección 3.2. `role` admite `Player`, `Organizer` o `Administrator`. La fecha de nacimiento se recibe como DateTime en formato ISO 8601. | **201 Created:** usuario creado. Header `Location: /api/v1/users/{id}` generado mediante `CreatedAtAction`. Body: representación del usuario, sin contraseña ni hash.<br>**400 Validation:** campos faltantes, nulos o inválidos; contraseña que no cumple la política; rol faltante o inválido.<br>**401:** token ausente o inválido.<br>**403:** el usuario no tiene rol Administrator.<br>**409 EmailAlreadyInUse / NicknameAlreadyInUse:** datos únicos ya utilizados.<br>**500:** error no previsto. |
| **PUT** /users/{id} — Modifica los datos de un usuario. **Roles:** Administrador | |
| Headers: Authorization, Content-Type: application/json.<br>Path: `id` (int, obligatorio).<br>Body: { "name", "lastName", "email", "nickname", "password", "birthDate", "role" }.<br>Todos los datos editables son obligatorios excepto `password`. Si se omite o es `null`, se conserva exactamente el hash anterior y las sesiones del usuario siguen abiertas. Una contraseña nueva se valida y hashea; una cadena vacía es inválida. | **200 OK:** representación actualizada del usuario. Si el body trae una contraseña nueva, se revocan todas las sesiones de ese usuario: sus tokens previos responden 401. La sesión del Administrador que hace el cambio no se toca.<br>**400 Validation:** datos faltantes, inválidos o contraseña nueva que no cumple las reglas.<br>**401:** token ausente o inválido.<br>**403:** el usuario no tiene rol Administrator.<br>**404 UserNotFound:** usuario inexistente o dado de baja.<br>**409 SelfModification:** el Administrador intenta modificarse a sí mismo.<br>**409 EmailAlreadyInUse / NicknameAlreadyInUse:** conflicto de unicidad.<br>**409 UserOrganizesActiveTournament / UserHasActiveRegistration:** intento de cambiar el rol de un usuario que mantiene compromisos activos.<br>**500:** error no previsto. |
| **DELETE** /users/{id} — Realiza la baja lógica de un usuario. **Roles:** Administrador | |
| Headers: Authorization.<br>Path: `id` (int, obligatorio). Sin body. | **204 No Content:** usuario dado de baja, sin cuerpo. Se revocan sus sesiones activas.<br>**401:** token ausente o inválido.<br>**403:** el usuario no tiene rol Administrator.<br>**404 UserNotFound:** usuario inexistente o ya eliminado.<br>**409 SelfDeletion:** el Administrador intenta eliminarse a sí mismo.<br>**409 UserHasUnresolvedBattles:** el usuario tiene batallas pendientes o en arbitraje.<br>**409 UserOrganizesActiveTournament:** organiza un torneo no finalizado ni cancelado.<br>**409 UserHasActiveRegistration:** mantiene una inscripción Accepted en un torneo no finalizado ni cancelado.<br>**500:** error no previsto. |

**Consideraciones de modificación y eliminación:** las validaciones de actualización se completan antes de modificar la entidad existente, evitando cambios parciales por errores de validación. El cambio de contraseña no revoca las sesiones actuales; la baja lógica sí revoca todas las sesiones del usuario. La baja conserva las referencias históricas en torneos, inscripciones y batallas.

**Ejemplo real (Postman, 2026-10-08).** Request: `POST {{baseUrl}}/users`, con token de Administrador y `Content-Type: application/json`, creando un usuario con rol `Player`.

Response: **201 Created**, header `Location: http://localhost:5193/api/v1/users/34`. Body con `id: 34`, `name: "Usuario"`, `lastName: "Prueba"`, `role: "Player"` y `elo: 1200`, además de email, nickname y fecha de nacimiento. No se devuelven `password` ni `passwordHash`.

La ejecución de `users → Crear Player` pasó **4/4 aserciones**. La ejecución completa de la carpeta de mantenimiento presentada en Postman terminó con **91/91 tests correctos**.

### 3.5 Catálogo de skills

**Resource:** /skills — **Description:** Catálogo general de habilidades (2.2). La administración gestiona su alta, edición, habilitación e inhabilitación; el acceso de lectura es público para cualquier usuario. Se permite la consulta anónima dado que no expone datos sensibles, resultando necesaria para la definición del repertorio propio (1.4) y la selección de obligatorias por torneo (2.4), además de figurar en el detalle público de cada competencia (1.3). El alta genera la habilidad en estado activo. Una habilidad inhabilitada no podrá incorporarse al repertorio ni marcarse como requerida (validado en 3.3 y 3.7); su inhabilitación carece de efecto retroactivo y únicamente modifica su condición actual.

No se implementa DELETE /skills/{id}: el alcance contempla alta, edición y lectura, utilizándose la desactivación a modo de baja lógica. El borrado físico afectaría la integridad de repertorios, requerimientos y turnos históricos. Un DELETE dedicado a inhabilitar rompería la semántica del protocolo HTTP, dado que el elemento permanece accesible y susceptible de reactivación. La modificación de estado se canaliza vía PATCH empleando { "isActive": bool } por constituir una actualización parcial sobre un atributo individual, siendo una operación idempotente y reversible. El método PUT sobreescribe exclusivamente los cinco atributos informativos sin alterar el estado, previniendo modificaciones accidentales durante la edición de datos. Se descartaron endpoints operativos como POST /skills/{id}/deactivate por incluir verbos en el segmento de la URI [6].

Los datos textuales se almacenan removiendo espacios sobrantes en las extremidades, aplicándose las restricciones de longitud sobre la cadena limpia. La clave identificadora resulta única e insensible a mayúsculas o minúsculas (por caso, AURA01 y aura01 generan conflicto). Frente a múltiples inconsistencias en el cuerpo recibido, se reportará únicamente el primer fallo detectado según la secuencia de campos: code, name, description, category y difficulty.

**Tabla 3-5.** Recurso Catálogo de skills: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **GET** /skills — Consulta el catálogo de habilidades con filtros opcionales. **Roles:** Anónimo, Jugador, Organizador, Administrador |
| Headers: Authorization (opcional, no altera el resultado de la consulta)<br>Query: active (bool, opcional), category (Gestual \| Vocal \| Baile \| Meme, opcional), difficulty (int, opcional), name (string, opcional, búsqueda parcial insensible a mayúsculas). Se aplican de manera conjunta mediante la conjunción lógica AND; su omisión total retorna el repertorio íntegro. | 200 OK Listado (puede ser vacío). [ { "id", "code", "name", "description", "category", "difficulty", "isActive" } ]<br>400 Valor de filtro inválido (categoría no contemplada, parámetro active no booleano o difficulty no numérico); el detalle se especifica en details<br>500 error no previsto |
| **GET** /skills/{id} — Obtiene una skill, activa o inactiva. **Roles:** Anónimo, Jugador, Organizador, Administrador |
| Headers: Authorization (opcional, no altera el resultado de la consulta)<br>Path: id (int, obligatorio) | 200 OK Skill encontrada. { "id", "code", "name", "description", "category", "difficulty", "isActive" }<br>404 SkillNotFound: la skill no existe. Si el identificador no es un entero (/skills/abc), la ruta resulta inválida y la respuesta llega sin cuerpo<br>500 error no previsto |
| **POST** /skills — Crea una skill (Queda activa). **Roles:** Administrador |
| Headers: Authorization, Content-Type: application/json<br>Body: { "code": string 5–20 alfanumérico, único, "name": string 3–40, "description": string 20–300, "category": "Gestual" \| "Vocal" \| "Baile" \| "Meme", "difficulty": int 1–5 } (todos obligatorios; isActive se omite y las propiedades adicionales son ignoradas) | 201 Created Habilidad registrada. Header Location: /api/v1/skills/{id}. Body: representación del recurso con "isActive": true<br>400 Datos inválidos (propiedad omitida, nula o vacía; extensión/rango fuera de especificación; clave no alfanumérica; categoría inexistente); message detalla la inconsistencia. Objeto vacío, JSON sintácticamente erróneo o discrepancia de tipo: mensaje general con el desglose en details<br>403 No es Administrator<br>409 SkillCodeAlreadyExists: la clave identificadora ingresada ya pertenece a otra habilidad<br>401 sin token o token inválido · 500 error no previsto |
| **PUT** /skills/{id} — Reemplaza los atributos descriptivos de una skill (no cambia su estado). **Roles:** Administrador |
| Headers: Authorization, Content-Type: application/json<br>Path: id (int, obligatorio)<br>Body: { "code", "name", "description", "category", "difficulty" } con las mismas reglas que el POST (todos obligatorios). El código se puede cambiar; la unicidad excluye a la propia skill, así que conservar el código actual no es conflicto | 200 OK Skill modificada. Representación actualizada; isActive conserva su valor<br>400 Datos inválidos: mismos casos que el POST<br>403 No es Administrator<br>404 SkillNotFound: la skill no existe<br>409 SkillCodeAlreadyExists: el código pertenece a otra skill<br>401 sin token o token inválido · 500 error no previsto |
| **PATCH** /skills/{id} — Activa o desactiva una skill. **Roles:** Administrador |
| Headers: Authorization, Content-Type: application/json<br>Path: id (int, obligatorio)<br>Body: { "isActive": bool } (obligatorio) | 200 OK Estado actualizado. Representación de la skill con el nuevo isActive; el resto de los atributos no cambia y no se modifica ningún otro recurso (sin efecto retroactivo)<br>400 isActive faltante, nulo o no booleano (por ejemplo "no")<br>403 No es Administrator<br>404 SkillNotFound: la skill no existe<br>401 sin token o token inválido · 500 error no previsto |
| **Ejemplo real** (API local, 2026-09-23). Request: POST {{baseUrl}}/skills con Content-Type: application/json<br>{ "code": "AURA01", "name": "Aura farming", "description": "Posar con calma absoluta mientras todo explota", "category": "Gestual", "difficulty": 3 }<br>Response: 201 Created con header Location: http://localhost:5193/api/v1/skills/1<br>{ "id": 1, "code": "AURA01", "name": "Aura farming", "description": "Posar con calma absoluta mientras todo explota", "category": "Gestual", "difficulty": 3, "isActive": true }<br>El mismo request por segunda vez responde 409 Conflict:<br>{ "status": 409, "error": "SkillCodeAlreadyExists", "message": "Ya existe una skill con el código 'AURA01'.", "details": [] } |

**Auditoría de skills (OD2-113-A).** POST, PUT y PATCH conservan sus requests, respuestas, autorizaciones y mensajes. El responsable se toma del usuario autenticado, nunca de un campo del JSON. El alta manual reutiliza el mismo camino transaccional de importación, sin nombre de importador; cada skill importada conserva un único registro que identifica su importador. Una modificación efectiva registra los campos cambiados con sus valores anteriores y nuevos; activar/desactivar registra la transición efectiva. Negocio y auditoría se confirman o revierten juntos. Los rechazos no escriben auditoría. Como acuerdo técnico de este incremento, no como respuesta docente, PUT sin cambios y PATCH al estado vigente mantienen su éxito/idempotencia sin inventar un evento. No se agrega un endpoint de consulta de auditoría: corresponde a OD2-114.

### 3.6 Torneos

**Resource:** /tournaments — **Description:** Torneos. El administrador los crea, modifica (solo Open) y cancela (Open, InProgress o Suspended; sus inscripciones Accepted pasan a Cancelled, y las batallas se cancelan desde 2.5, cuando existan). Cualquiera consulta listado y detalle; el anónimo no ve torneos Cancelled y sí ve los Suspended, con su motivo (3.10.1). Cancelar es PATCH /tournaments/{id} con { "status": "Cancelled" }, y no DELETE /tournaments/{id} ni POST /tournaments/{id}/cancel: el torneo cancelado sigue existiendo y se consulta, así que un DELETE exitoso contradiría la semántica de HTTP, y el endpoint de acción pondría un verbo en la URI. Es el mismo criterio que la desactivación de skills (3.5), y finalizar (3.10) usa el mismo PATCH con Finished. Las fechas son días, en ISO 8601 sin hora (2026-10-23) y se validan juntas: en el alta, inicio no anterior a hoy; en el alta y en la modificación, fin posterior al inicio. La modificación de un torneo Abierto acepta una fecha de inicio ya pasada, porque la regla "inicio no anterior a hoy" es solo del alta (2.3). El detalle devuelve en una sola llamada obligatorias, inscriptos y el cuadro completo (1.3). Los dos GET aceptan Authorization opcional: sin header responden como anónimo y con un token inválido dan 401, en lugar de degradar en silencio a anónimo. Responden con Cache-Control: no-store, porque el resultado depende de quién pregunta y cambia con cada batalla.

**Tabla 3-6.** Recurso Torneos: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **GET** /tournaments — Lista torneos con filtros opcionales. **Roles:** Anónimo (sin Cancelled), Jugador, Organizador, Administrador |
| Headers: Authorization (opcional)<br>Query: status (Open \| InProgress \| Suspended \| Finished \| Cancelled, opcional), from y to (fecha ISO 8601, opcionales, rango por superposición: entra el torneo con fin ≥ from e inicio ≤ to), name (string, opcional, coincidencia parcial), mandatorySkillId (int, opcional) | 200 OK Listado (puede ser vacío). [ { "id": 1, "code": "AURA2026", "name": "Torneo de primavera", "description": "Torneo abierto a todos los jugadores", "status": "Open", "startDate": "2026-10-23", "endDate": "2026-10-25", "capacity": 8, "acceptedRegistrations": 0, "organizerId": 2, "organizerName": "Organizador FarmeORT", "eloRule": { "id": 1, "name": "Estándar", "kFactor": 32 } } ] Header Cache-Control: no-store. organizerName es nombre y apellido del Organizador; acceptedRegistrations cuenta solo inscripciones Accepted. Un torneo Suspended trae además suspensionReason (3.10.1); en los demás estados el campo no aparece.<br>400 Valor de filtro inválido (estado desconocido, fecha mal formada, to < from)<br>401 token inválido (sin Authorization se responde como anónimo) · 500 error no previsto |
| **GET** /tournaments/{id} — Detalle completo del torneo (cuadro incluido). **Roles:** Anónimo (salvo Cancelled), Jugador, Organizador, Administrador |
| Headers: Authorization (opcional)<br>Path: id (int, obligatorio) | 200 OK Torneo encontrado. { "id": 1, "code": "AURA2026", "name": "Torneo de primavera", "description": "Torneo abierto a todos los jugadores", "status": "Open", "startDate": "2026-10-23", "endDate": "2026-10-25", "capacity": 8, "acceptedRegistrations": 0, "organizerId": 2, "organizerName": "Organizador FarmeORT", "eloRule": { "id": 1, "name": "Estándar", "kFactor": 32 }, "mandatorySkills": [ { "id": 1, "code": "POSE01", "name": "Pose epica", "description": "Pose que sube el aura del jugador", "category": "Gestual", "difficulty": 2, "isActive": true } ], "players": [], "rounds": [] } Además de los campos del listado: mandatorySkills con la representación de cada skill; players con los inscriptos Accepted y Eliminated (no los Cancelled), cada uno con id, nickname, elo actual y status (decisión de la bitácora del 2026-10-04, pendiente de la respuesta del foro); rounds con el cuadro completo (vacío hasta generar la primera ronda): cada ronda con su número y sus batallas, y cada batalla con id, status, sus dos participantes y winnerId (id del jugador ganador, null hasta el fallo), con la misma representación que la generación de rondas (3.9). Header Cache-Control: no-store.<br>404 El torneo no existe, o está Cancelled y el request es anónimo: 404 TournamentNotFound y no 403, porque para el anónimo un torneo Cancelled no existe; el mensaje es el mismo que el de un id inexistente<br>401 token inválido (sin Authorization se responde como anónimo) · 500 error no previsto |
| **POST** /tournaments — Crea un torneo. **Roles:** Administrador |
| Headers: Authorization, Content-Type: application/json<br>Body: { "code": string 5–20 alfanumérico, único, "name": string 5–60, "description": string 20–500, "startDate": fecha ≥ hoy, "endDate": fecha > startDate, "capacity": int potencia de 2 entre 4 y 64, "organizerId": int (usuario con rol Organizer), "eloRuleId": int positivo (regla existente) } (todos obligatorios; fechas sin hora, por ejemplo 2026-10-23) | 201 Created Torneo creado en estado Open. Header Location: /api/v1/tournaments/{id}. Body: representación del torneo<br>**400** Campos faltantes o fuera de rango (código no alfanumérico, nombre o descripción fuera de largo), fechas faltantes, inicio anterior a hoy o fin no posterior al inicio, cupo fuera de 4–64 o que no es potencia de 2, organizerId faltante; eloRuleId faltante, nulo, no positivo o de tipo incorrecto<br>403 No es Administrator<br>**404** UserNotFound: organizerId no existe \| EloRuleNotFound: eloRuleId no existe<br>409 TournamentCodeAlreadyExists \| OrganizerRoleRequired (el usuario indicado no tiene rol Organizer)<br>401 sin token o token inválido · 500 error no previsto |
| **PUT** /tournaments/{id} — Modifica un torneo (solo en Open). **Roles:** Administrador |
| Headers: Authorization, Content-Type: application/json<br>Path: id (int, obligatorio)<br>Body: { "code", "name", "description", "startDate", "endDate", "capacity", "organizerId", "eloRuleId" } (representación completa; endDate debe ser posterior a startDate y startDate puede ser anterior a hoy, sin comparar contra la fecha guardada). Conservar el código propio no es conflicto: la unicidad excluye al torneo. Las skills obligatorias no se tocan acá (3.7) | 200 OK Torneo modificado. Representación actualizada<br>400 Campos inválidos<br>403 No es Administrator<br>**404** TournamentNotFound: el torneo no existe \| UserNotFound: organizerId no existe \| EloRuleNotFound: eloRuleId no existe<br>**409** TournamentNotOpen (solo se modifica en Open) \| TournamentCodeAlreadyExists \| OrganizerRoleRequired \| TournamentCapacityBelowRegistrations (el cupo no puede quedar por debajo de las inscripciones Accepted; aclaración del foro del 10/09). Si se rechaza, el torneo no queda modificado<br>401 sin token o token inválido · 500 error no previsto |
| **PATCH** /tournaments/{id} — Cancela un torneo Open, InProgress o Suspended (sus inscripciones Accepted y sus batallas Pending o InArbitration pasan a Cancelled; las Eliminated y las batallas Finished quedan como historia). **Roles:** Administrador |
| Headers: Authorization, Content-Type: application/json<br>Path: id (int, obligatorio)<br>Body: { "status": "Cancelled" } (obligatorio; el mismo PATCH con Finished finaliza el torneo, 3.10, y con Suspended o InProgress lo suspende o lo reanuda, 3.10.1; Open se rechaza porque es el estado inicial) | **200 OK** Torneo cancelado. Representación del torneo con "status": "Cancelled"<br>**400** status faltante, nulo, desconocido u Open<br>403 No es Administrator ni Organizer \| Forbidden: un Organizer pidió Cancelled (solo el Administrador cancela)<br>**404** TournamentNotFound: el torneo no existe<br>409 TournamentCannotBeCancelled: el torneo ya está Finished o Cancelled<br>401 sin token o token inválido · 500 error no previsto |
| **Ejemplo real (API local, 2026-10-03).** Request: PATCH {{baseUrl}}/tournaments/1 con Content-Type: application/json y { "status": "Cancelled" }. Response: 200 OK { "id": 1, "code": "AURA2026", "name": "Torneo de primavera", "description": "Torneo abierto a todos los jugadores", "startDate": "2026-10-23", "endDate": "2026-10-25", "capacity": 8, "organizerId": 2, "status": "Cancelled" }. El mismo request por segunda vez responde 409 Conflict: { "status": 409, "error": "TournamentCannotBeCancelled", "message": "Solo se puede cancelar un torneo Abierto o En curso.", "details": [] }. Consulta (API local, 2026-10-04): GET {{baseUrl}}/tournaments?name=primavera&from=2026-10-01&to=2026-10-31 sin Authorization responde 200 OK con el listado de arriba; GET {{baseUrl}}/tournaments/2 sin Authorization, sobre un torneo Cancelled, responde 404 Not Found: { "status": 404, "error": "TournamentNotFound", "message": "No existe un torneo con id 2.", "details": [] }; y GET {{baseUrl}}/tournaments?from=2026-10-31&to=2026-10-01 responde 400 Bad Request: { "status": 400, "error": "Validation", "message": "La fecha 'from' del filtro no puede ser posterior a la fecha 'to'.", "details": [] } |

**Regla de ELO (Ob2, OD2-102).** `eloRuleId` se exige tanto en POST como en PUT: no se elige Estándar de forma implícita. La migración asigna la regla de id 1 a los torneos anteriores, conservando el nombre y el K que tenga guardados. El torneo mantiene una referencia a la regla, sin copiar K. Listado, detalle y respuestas de escritura exponen `eloRule: { id, name, kFactor }` con sus valores actuales. La asignación solo se modifica mientras el torneo está Open; cambiar el K o el nombre de una regla desde `/elo-rules/{id}` sí está permitido aunque existan torneos En curso.

**Auditoría de torneos (OD2-113-B).** El alta y la edición registran al Administrador autenticado, aunque el organizador asignado sea otra persona. La edición registra solo los campos que cambian, con sus valores anteriores y nuevos; una reasignación ELO identifica ambas reglas por nombre e id. Un PUT idéntico conserva el éxito sin generar auditoría. Cancelar, finalizar, suspender y reanudar registran el estado anterior y el nuevo con el actor autorizado (la suspensión agrega el motivo, 3.10.1), sin alterar los efectos sobre campeón, inscripciones y batallas. El guardado y el registro de auditoría se confirman o revierten juntos. No cambian los cuerpos HTTP, los permisos ni los rechazos existentes.

### 3.7 Skills obligatorias de un torneo

**Auditoría (acuerdo del equipo en la review de PR #57).** Cambiar el conjunto cuenta como modificación del torneo. Validaciones de negocio, captura de códigos anteriores, reemplazo, persistencia y registro se ejecutan dentro de una única transacción. El responsable es el Organizador autenticado que ya recibe el servicio. La descripción muestra los códigos antes → después, usando `ninguna` para el conjunto vacío. Repetir IDs o enviar más de dos sigue siendo inválido; repetir una solicitud válida o cambiar únicamente su orden no genera un evento. La igualdad se define por pertenencia al conjunto, pues el contrato no asigna prioridad al orden; se conserva el orden recibido en la respuesta y el guardado existentes. Los rechazos no generan auditoría. Este acuerdo sustituye la decisión pendiente de 113-C: no se encontró `aclaraciones-foro-ob2.md` §5 en el workspace y no se atribuye el criterio al docente.

**Resource:** /tournaments/{tournamentId}/mandatory-skills — **Description:** Skills (0 a 2, sin repetir) que todo inscripto Accepted debe tener declaradas en su repertorio. Una skill nueva debe estar activa; una ya asociada puede conservarse o quitarse aunque se haya desactivado después, porque la inhabilitación no es retroactiva (2.2 y 2.4). Solo el organizador del torneo las define y solo con el torneo Open; si algún inscripto no tiene alguna, se rechaza indicando qué jugadores no cumplen. Sub-recurso de torneo: la obligatoriedad es de la relación torneo–skill. Se definen con un PUT del conjunto completo ({ "skillIds": [...] }) en lugar de POST y DELETE /{skillId} por skill: el máximo de 2 y la no repetición son reglas del conjunto, el PUT es idempotente, permite pasar de {A, B} a {C, D} sin estados intermedios y [] deja el torneo sin obligatorias. No van en el PUT /tournaments/{id} de 3.6 porque las define otro actor (el Organizador del torneo, no el Administrador). La consulta comparte la visibilidad del detalle de torneo (3.6): es anónima salvo para torneos Cancelled, que requieren una sesión válida de cualquier rol. Si se envía un token inválido, responde 401.

**Tabla 3-7.** Recurso Skills obligatorias de un torneo: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **GET** /tournaments/{tournamentId}/mandatory-skills — Lista las skills obligatorias del torneo. **Roles:** Anónimo, Jugador, Organizador, Administrador |
| Headers: Authorization (opcional, token sin Bearer)<br>Path: tournamentId (int, obligatorio) | 200 OK Listado (0 a 2 elementos, en el orden en que se definieron). [ { "id", "code", "name", "description", "category", "difficulty", "isActive" } ]. Misma visibilidad que el detalle de torneo: cualquier rol autenticado puede consultar Cancelled. Header Cache-Control: no-store.<br>401 Unauthorized: token inválido<br>404 TournamentNotFound: el torneo no existe o está Cancelled y la consulta es anónima (mismo cuerpo de error)<br>500 error no previsto |
| **PUT** /tournaments/{tournamentId}/mandatory-skills — Define las skills obligatorias, reemplazando las anteriores. **Roles:** Organizador (del torneo) |
| Headers: Authorization, Content-Type: application/json<br>Path: tournamentId (int, obligatorio)<br>Body: { "skillIds": [int] } (obligatorio; 0 a 2 ids de skills distintas; [] quita todas) | 200 OK Skills definidas. Body: el listado de las skills obligatorias, igual que el GET<br>400 skillIds faltante o nulo, más de 2 skills o skills repetidas<br>403 No es Organizer (Forbidden) \| NotTournamentOrganizer: es Organizer, pero de otro torneo<br>404 TournamentNotFound: el torneo no existe \| SkillNotFound: algún id no existe en el catálogo<br>409 TournamentNotOpen \| InactiveSkill (alguna skill nueva del pedido está inactiva; las ya asociadas se pueden conservar o quitar) \| PlayersMissingMandatorySkill (inscriptos Accepted sin alguna de las skills en su repertorio; el mensaje lista sus nicknames). Si se rechaza, el torneo no queda modificado<br>401 sin token o token inválido · 500 error no previsto |
| **Ejemplo real** (API local, 2026-10-03). Request: PUT {{baseUrl}}/tournaments/1/mandatory-skills con Authorization: <token del organizador>, Content-Type: application/json y { "skillIds": [1, 2] }. Response: 200 OK [ { "id": 1, "code": "AURA01", "name": "Aura farming", "description": "Posar con calma absoluta mientras todo explota", "category": "Gestual", "difficulty": 3, "isActive": true }, { "id": 2, "code": "GRITO01", "name": "Grito de aura", "description": "Un grito que hace temblar a todo el estadio", "category": "Vocal", "difficulty": 2, "isActive": true } ]. GET {{baseUrl}}/tournaments/1/mandatory-skills sin token devuelve el mismo listado.<br>Con la skill 3 inactiva, { "skillIds": [1, 3] } responde 409 Conflict: { "status": 409, "error": "InactiveSkill", "message": "La skill 3 está inactiva y no puede ser obligatoria en un torneo.", "details": [] } |

### 3.8 Inscripciones

**Resource:** /tournaments/{tournamentId}/registrations y /registrations — **Description:** Inscripción de un jugador a un torneo (Registration). Nace Accepted si pasa las validaciones de 1.5; estados finales Cancelled y Eliminated (este último lo pone el fallo de una batalla, 3.13). Solo el rol Player se inscribe (aclaración del foro del 07/09). Cancelar es PATCH de la inscripción con { "status": "Cancelled" } y no DELETE: la inscripción cancelada sigue existiendo como historia (la consultan 1.6 y el ranking por torneo), con el mismo criterio que skills (3.5) y torneos (3.6). Reinscribirse después de cancelar crea una inscripción nueva (201) en lugar de reactivar la anterior: cada inscripción es un hecho con su estado, y solo una Accepted impide volver a inscribirse. Las Cancelled no ocupan cupo. Creación y cancelación cuelgan del torneo; la consulta con filtros (1.6) va en /registrations porque su alcance depende del rol y abarca varios torneos (jugador: propias; organizador: sus torneos; administrador: todas).

**Tabla 3-8.** Recurso Inscripciones: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **POST** /tournaments/{tournamentId}/registrations — Inscribe al jugador autenticado. **Roles:** Jugador |
| Headers: Authorization<br>Path: tournamentId (int, obligatorio; si no es entero la ruta no existe y responde 404 sin cuerpo)<br>Body: — (el jugador se toma del token) | 201 Created Inscripción aceptada. Body: { "id", "playerId", "nickname", "status": "Accepted" }. Sin header Location: no hay GET de inscripción individual, el recurso consultable es el listado de 1.6<br>403 No tiene rol Player<br>404 TournamentNotFound: el torneo no existe<br>409, en este orden: TournamentNotOpen \| PlayerAlreadyRegistered (ya tiene una inscripción Accepted en el torneo) \| MandatorySkillsNotDeclared (el mensaje lista los ids de las skills obligatorias que faltan en el repertorio) \| TournamentCapacityReached (las Accepted ya igualan el cupo)<br>401 sin token o token inválido · 500 error no previsto |
| **PATCH** /tournaments/{tournamentId}/registrations/{registrationId} — Cancela la inscripción propia. **Roles:** Jugador |
| Headers: Authorization, Content-Type: application/json<br>Path: tournamentId (int, obligatorio), registrationId (int, obligatorio)<br>Body: { "status": "Cancelled" } (obligatorio; es el único valor que acepta) | 200 OK Inscripción cancelada. { "id", "playerId", "nickname", "status": "Cancelled" }<br>400 status faltante, nulo, desconocido o distinto de Cancelled<br>403 No tiene rol Player \| NotRegistrationOwner: la inscripción es de otro jugador<br>404 TournamentNotFound \| RegistrationNotFound: la inscripción no existe en ese torneo<br>409 TournamentNotOpen (solo se cancela mientras el torneo está Open) \| RegistrationCannotBeCancelled (ya estaba Cancelled o Eliminated)<br>401 sin token o token inválido · 500 error no previsto |
| **GET** /registrations — Consulta inscripciones con alcance por rol. **Roles:** Jugador (propias), Organizador (de sus torneos), Administrador (todas) |
| Headers: Authorization<br>Query: tournamentId (int, opcional), status (Accepted \| Cancelled \| Eliminated, opcional), from y to (fecha ISO 8601, opcionales, sobre el día de registeredAt en la hora local del servidor) | 200 OK Listado (puede ser vacío), con alcance por rol: Jugador ve las propias, Organizador las de sus torneos, Administrador todas. [ { "id", "tournamentId", "tournamentCode", "playerId", "nickname", "elo", "status", "registeredAt" } ] (registeredAt: fecha y hora UTC de la inscripción). Header Cache-Control: no-store.<br>400 Valor de filtro inválido (estado desconocido, fecha mal formada) o to < from<br>403 NotTournamentOrganizer: el Organizador filtró por tournamentId de un torneo que no organiza<br>404 TournamentNotFound: el tournamentId del filtro no existe<br>401 sin token o token inválido · 500 error no previsto |
| **Ejemplo real** (flujo de RegistrationIntegrationTests, 2026-10-04; reemplazar por una captura de Postman al armar el PDF). Request: POST {{baseUrl}}/tournaments/1/registrations con Authorization: <token del jugador>, sin body. Response: 201 Created { "id": 1, "playerId": 3, "nickname": "Juan123", "status": "Accepted" }. El mismo request por segunda vez responde 409 Conflict: { "status": 409, "error": "PlayerAlreadyRegistered", "message": "El jugador Juan123 ya está inscripto en el torneo.", "details": [] }. PATCH {{baseUrl}}/tournaments/1/registrations/1 con { "status": "Cancelled" } responde 200 OK { "id": 1, "playerId": 3, "nickname": "Juan123", "status": "Cancelled" }. |
| **Ejemplo real** (flujo de RegistrationQueryIntegrationTests, 2026-10-07; registeredAt con el formato que devuelve la API local desde el 2026-10-08). Request: GET {{baseUrl}}/registrations?status=Cancelled con Authorization: <token del administrador>. Response: 200 OK [ { "id": 1, "tournamentId": 1, "tournamentCode": "AURA2026", "playerId": 3, "nickname": "Juan123", "elo": 1200, "status": "Cancelled", "registeredAt": "2026-10-08T15:00:14.9184565Z" } ], Header Cache-Control: no-store. Con status=Foo responde 400: { "status": 400, "error": "Validation", "message": "La solicitud tiene campos con un tipo o formato inválido.", "details": [ "status: ..." ] }. |

### 3.9 Rondas

**Auditoría del inicio (OD2-113-B).** La primera ronda registra la transición Abierto → En curso con el Organizador autenticado que la generó. Ronda, batallas y auditoría se guardan en una sola transacción. Las rondas posteriores no registran otro inicio, y una generación rechazada no genera auditoría.

**Resource:** /tournaments/{tournamentId}/rounds — **Description:** Generación y consulta de las rondas de un torneo. La primera ronda requiere que el torneo esté Open y que las inscripciones Accepted completen exactamente el cupo; al generarse, el torneo pasa a InProgress. Las rondas posteriores requieren que todas las batallas anteriores estén resueltas y que queden al menos dos inscripciones Accepted. Cuando sobrevive un único jugador corresponde finalizar el torneo (3.10). Un torneo Suspendido no genera rondas: la operación responde 409 `TournamentNotInProgress` (OD2-110).

El emparejamiento ordena a los jugadores por ELO descendente, desempata por identificador ascendente y enfrenta extremos (primero contra último, segundo contra penúltimo). Comienza cada batalla el jugador con mayor ELO; si ambos tienen el mismo, se decide al azar.

Se utiliza POST sobre la colección de rondas porque la operación crea un nuevo recurso Round junto con sus batallas. Se descartó una ruta con verbos como `/generate-round`.

**Tabla 3-9.** Recurso Rondas: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **POST** /tournaments/{tournamentId}/rounds — Genera la siguiente ronda. **Roles:** Organizador dueño del torneo. | |
| Headers: Authorization (token sin Bearer).<br>Path: tournamentId (int, obligatorio).<br>Body: — | **201 Created:** ronda generada. Body: { "id": int, "number": int, "battles": array }. Cada batalla incluye `id`, `status`, `participants` y `winnerId`. Cada participante incluye `registrationId`, `playerId`, `nickname`, `eloBefore` y `playsFirst`. Las batallas nuevas tienen status Pending y winnerId null. No se emite Location.<br>**401:** token ausente o inválido.<br>**403 Forbidden / NotTournamentOrganizer:** rol incorrecto o el Organizador no es dueño del torneo.<br>**404 TournamentNotFound:** torneo inexistente.<br>**409**, según la precondición incumplida: `TournamentNotInProgress`, `TournamentNotOpen`, `TournamentCapacityNotFilled`, `TournamentHasUnresolvedBattles` o `NotEnoughRoundParticipants`. Los rechazos por estas validaciones no generan rondas parciales ni cambian el estado del torneo.<br>**500:** error no previsto. |
| **GET** /tournaments/{tournamentId}/rounds — Consulta las rondas generadas. **Roles:** Anónimo, Jugador, Organizador, Administrador. | |
| Headers: Authorization (opcional, token sin Bearer).<br>Path: tournamentId (int, obligatorio).<br>Body: — | **200 OK:** array de rondas con la misma estructura del POST. Puede estar vacío si el torneo todavía no comenzó. Las batallas reflejan su estado actual y el winnerId del jugador ganador cuando existe. Misma visibilidad que el detalle de torneo: cualquier rol autenticado puede consultar Cancelled. Header Cache-Control: no-store.<br>**401 Unauthorized:** token inválido.<br>**404 TournamentNotFound:** torneo inexistente o Cancelled consultado por un anónimo (mismo cuerpo de error).<br>**500:** error no previsto. |

**Ejemplo real (Postman, 2026-10-08).**

Request: `POST {{baseUrl}}/tournaments/9/rounds`, con `Authorization: [OCULTO]` del Organizador dueño. Sin body.

Response: **201 Created**, sin header Location.

Resultado obtenido:
- Ronda: `id = 5`, `number = 1`.
- Batallas: `id = 8` e `id = 9`, ambas con `status = "Pending"` y `winnerId = null`.
- Primera batalla: jugadores 36 y 39; el 36 comienza (`playsFirst = true`).
- Segunda batalla: jugadores 37 y 38; el 37 comienza (`playsFirst = true`).
- Cada batalla contiene dos participantes con `registrationId`, `playerId`, `nickname`, `eloBefore` y `playsFirst`.

La ejecución de Postman confirmó la creación de una ronda con dos batallas y cuatro jugadores distintos. Las tres aserciones de esta solicitud finalizaron correctamente.

### 3.10 Finalización del torneo

**Resource:** /tournaments/{id} — **Description:** Finalización de un torneo mediante `PATCH` de estado. Requiere que esté InProgress, sin batallas pendientes y con exactamente una inscripción Accepted, cuyo jugador será proclamado campeón. Solo el Organizador dueño puede finalizarlo; el Administrador únicamente puede cancelar (3.6). Un torneo Suspendido no se finaliza: responde 409 `TournamentNotInProgress` aunque tenga una única inscripción Accepted (OD2-110).

**Tabla 3-10.** Recurso Finalización del torneo: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **PATCH** /tournaments/{id} — Finaliza el torneo. **Roles:** Organizador dueño. | |
| Headers: Authorization, Content-Type: application/json. Path: id (int, obligatorio). Body: `{ "status": "Finished" }`. | **200 OK:** torneo actualizado con `id`, `code`, `name`, `description`, `startDate`, `endDate`, `capacity`, `organizerId`, `status` y `champion: { id, nickname }`.<br>**400:** body inválido, status faltante, desconocido u Open.<br>**401:** token ausente o inválido.<br>**403:** rol no permitido o `NotTournamentOrganizer`.<br>**404:** `TournamentNotFound`.<br>**409:** `TournamentNotInProgress`, `TournamentHasUnresolvedBattles`, `TournamentRoundsMissing` o `TournamentHasNoSurvivor`.<br>**500:** error no previsto. |

**Ejemplo real (Postman, 2026-10-08).**

Request: `PATCH {{baseUrl}}/tournaments/8`, con Authorization del Organizador.

Body: `{ "status": "Finished" }`

Response: **200 OK**

`{ "id": 8, "code": "Flj97bd81v4", "name": "Torneo de finalización", "description": "Torneo de prueba para la finalización con campeón", "startDate": "2026-10-15", "endDate": "2026-10-17", "capacity": 4, "organizerId": 28, "status": "Finished", "champion": { "id": 29, "nickname": "fp1lj97bd81v4" } }`

#### 3.10.1 Suspender y reanudar un torneo (OD2-109)

**Resource:** /tournaments/{id} — **Description:** Suspensión y reanudación de un torneo con el mismo `PATCH` de estado que cancelar (3.6) y finalizar (3.10). Solo se suspende un torneo InProgress y solo se reanuda uno Suspended. El motivo se guarda con el torneo (foro del 15/10), recortado y de 10 a 200 caracteres. Listado, detalle y respuestas del PATCH lo muestran como `suspensionReason` mientras el torneo está Suspended; al reanudar se borra y la historia queda en la auditoría (3.17). Quién puede hacer cada transición depende del estado destino (decisión D9): suspender y reanudar, como finalizar, son del Organizador dueño; cancelar sigue siendo del Administrador, también desde Suspended. El anónimo ve el torneo Suspended en listado y detalle, con su estado real, y el filtro `status=Suspended` lo encuentra. Mientras el torneo está Suspended no se puede lanzar una skill ni fallar una batalla (409 `TournamentSuspended`, con el motivo en el `message`), ni generar rondas o finalizar (409 `TournamentNotInProgress`), ni modificarlo o cambiar sus obligatorias (409 `TournamentNotOpen`); suspender y reanudar conservan los turnos, el estado de las batallas y las inscripciones (OD2-110). [Diagrama de estados del torneo](diagramas/estados-torneo.png).

**Tabla 3-10-1.** Suspender y reanudar: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **PATCH** /tournaments/{id} — Suspende el torneo. **Roles:** Organizador dueño | |
| Headers: Authorization, Content-Type: application/json. Path: id (int, obligatorio). Body: `{ "status": "Suspended", "reason": string 10–200 }` (reason obligatorio; se recorta antes de medir el largo) | **200 OK:** representación del torneo con `"status": "Suspended"` y `suspensionReason`.<br>**400:** `Validation`: reason faltante, nulo o con menos de 10 o más de 200 caracteres.<br>**401:** token ausente o inválido.<br>**403:** rol distinto de Organizer o Administrator; `Forbidden` si lo pide un Administrator; `NotTournamentOrganizer` si es otro Organizador.<br>**404:** `TournamentNotFound`.<br>**409:** `TournamentNotInProgress`: el torneo no está InProgress (Open, ya Suspended, Finished o Cancelled).<br>**500:** error no previsto. |
| **PATCH** /tournaments/{id} — Reanuda el torneo. **Roles:** Organizador dueño | |
| Headers: Authorization, Content-Type: application/json. Path: id (int, obligatorio). Body: `{ "status": "InProgress" }` (reason se ignora) | **200 OK:** representación del torneo con `"status": "InProgress"` y sin `suspensionReason`.<br>**401:** token ausente o inválido.<br>**403:** `Forbidden` si lo pide un Administrator; `NotTournamentOrganizer` si es otro Organizador.<br>**404:** `TournamentNotFound`.<br>**409:** `TournamentNotSuspended`: el torneo no está Suspended.<br>**500:** error no previsto. |

**Ejemplo real (API local con SQL Server, newman, 2026-11-14).**

Request: `PATCH {{baseUrl}}/tournaments/51`, con Authorization del Organizador dueño. Body: `{ "status": "Suspended", "reason": "  Corte de luz en la sede  " }`

Response: **200 OK** `{ "id": 51, "code": "R6c6b197c8362", "name": "Torneo de rondas R", "description": "Torneo de prueba de generación y finalización de rondas", "startDate": "2026-11-21", "endDate": "2026-11-23", "capacity": 4, "organizerId": 131, "status": "Suspended", "eloRule": { "id": 1, "name": "Estándar", "kFactor": 32 }, "suspensionReason": "Corte de luz en la sede" }`

El mismo request otra vez responde **409 Conflict** `{ "status": 409, "error": "TournamentNotInProgress", "message": "Solo se puede suspender un torneo En curso.", "details": [] }`; con `"reason": "Falla"` responde **400 Bad Request** `{ "status": 400, "error": "Validation", "message": "El motivo de la suspensión debe tener entre 10 y 200 caracteres.", "details": [] }`; y `{ "status": "InProgress" }` lo reanuda con **200 OK** y la misma representación con `"status": "InProgress"`, sin `suspensionReason`.

Con el torneo suspendido, `POST /battles/{id}/turns` responde **409 Conflict** `{ "status": 409, "error": "TournamentSuspended", "message": "No se puede lanzar una skill mientras el torneo está Suspendido. Motivo: Falla técnica en el servidor.", "details": [] }` y `POST /battles/{id}/verdict` responde igual con "fallar una batalla"; la batalla conserva sus turnos y no cambia de estado ni de ELO. `POST /tournaments/{id}/rounds` y el `PATCH` con `Finished` responden **409** `TournamentNotInProgress`, y modificar el torneo o sus obligatorias responde **409** `TournamentNotOpen`.

### 3.11 Batallas

**Resource:** /battles — **Description:** Batallas de un torneo: listado con filtros (torneo obligatorio) y detalle con la secuencia de turnos, el fallo y el ELO ganado o perdido por cada jugador (1.7). Alcance por rol: el Jugador ve las batallas de los torneos en los que participa, es decir, en los que tiene una inscripción Accepted o Eliminated o jugó alguna batalla (así quien jugó sigue viendo sus batallas si el torneo se cancela, y quien canceló su inscripción antes de jugar no las ve; bitácora del 2026-10-15); el listado y el detalle de un torneo en el que no participa son 403 NotBattleParticipant, el Organizador solo las de sus torneos (403 NotTournamentOrganizer, en listado y detalle) y el Administrador todas. Colección de primer nivel (/battles?tournamentId=) y no /tournaments/{id}/rounds/{n}/battles: evita tres niveles de anidamiento [6]; el filtro obligatorio cumple el mismo papel y el id de batalla es global. La batalla no conoce su torneo ni su ronda: el servicio arma el detalle (BattleDetail) recorriendo el agregado Tournament. eloDelta es eloAfter − eloBefore, positivo para el ganador y negativo para el perdedor; eloBefore es el ELO al crearse la batalla y el fallo lo reemplaza por el ELO al momento de fallar (el que usa el cálculo de 1.10, que puede haber cambiado si el jugador jugó en otro torneo), de modo que eloDelta es exactamente lo ganado o perdido en esa batalla; eloAfter y eloDelta son null hasta el fallo. currentPlayerId es el jugador al que le toca el turno mientras la batalla está Pending, y null en cualquier otro estado. Cada turno guarda su fecha de lanzamiento (castAt, UTC).

**Tabla 3-11.** Recurso Batallas: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **GET** /battles — Lista batallas de un torneo con filtros. **Roles:** Jugador (de los torneos en los que participa), Organizador (de sus torneos), Administrador (todas) |
| Headers: Authorization<br>Query: tournamentId (int, obligatorio), status (Pending \| InArbitration \| Finished \| Cancelled, opcional), round (int, número de ronda, opcional), playerId (int, opcional: batallas donde juega ese jugador) | 200 OK Listado (puede ser vacío), en orden de ronda. [ { "id", "tournamentId", "round", "status", "participants": [ { "playerId", "nickname", "playsFirst", "isWinner", "eloBefore", "eloAfter", "eloDelta" } ], "currentPlayerId" } ]<br>400 Validation: falta tournamentId \| status desconocido o filtro no numérico<br>403 NotBattleParticipant: es Player y no participa del torneo \| NotTournamentOrganizer: es Organizer, pero de otro torneo<br>404 TournamentNotFound: el torneo no existe<br>401 sin token o token inválido · 500 error no previsto |
| **GET** /battles/{id} — Detalle de una batalla (turnos, fallo y ELO). **Roles:** Jugador (inscripto en el torneo), Organizador (del torneo), Administrador |
| Headers: Authorization<br>Path: id (int, obligatorio) | 200 OK Batalla encontrada. { "id", "tournamentId", "round", "status", "participants": [ { "playerId", "nickname", "playsFirst", "isWinner", "eloBefore", "eloAfter", "eloDelta" } ], "currentPlayerId", "turns": [ { "turnNumber", "playerId", "nickname", "skill": { representación de la skill }, "castAt" } ], "verdictComment", "finishedAt" }. turns en orden de lanzamiento; verdictComment y finishedAt null hasta el fallo<br>403 NotBattleParticipant: el Jugador no participa del torneo de la batalla \| NotTournamentOrganizer: el Organizador no organiza su torneo<br>404 BattleNotFound: la batalla no existe, o id no numérico<br>401 sin token o token inválido · 500 error no previsto |
| **Ejemplo real** (API local, 2026-10-06, después de la carpeta battles de Postman). GET {{baseUrl}}/battles?tournamentId=1&round=1 con Authorization: <token del administrador> → 200 OK [ { "id": 1, "tournamentId": 1, "round": 1, "status": "Finished", "participants": [ { "playerId": 24, "nickname": "bp14bf33e83d07f", "playsFirst": true, "isWinner": false, "eloBefore": 1200, "eloAfter": 1184, "eloDelta": -16 }, { "playerId": 27, "nickname": "bp44bf33e83d07f", "playsFirst": false, "isWinner": true, "eloBefore": 1200, "eloAfter": 1216, "eloDelta": 16 } ], "currentPlayerId": null }, { "id": 2, ... } ]. GET {{baseUrl}}/battles/1 → 200 OK { "id": 1, "tournamentId": 1, "round": 1, "status": "Finished", "participants": [ (los mismos dos) ], "currentPlayerId": null, "turns": [ { "turnNumber": 1, "playerId": 24, "nickname": "bp14bf33e83d07f", "skill": { "id": 2, "code": "B24bf33e83d07f", "name": "Skill de batalla 2", "description": "Skill del catálogo para probar los lanzamientos", "category": "Gestual", "difficulty": 3, "isActive": true }, "castAt": "2026-10-06T23:20:58.4737514Z" }, { "turnNumber": 2, "playerId": 27, ... }, (8 turnos) ], "verdictComment": "El jugador ganó por mejor ejecución del aura.", "finishedAt": "2026-10-06T23:21:01.3671254Z" }. GET {{baseUrl}}/battles sin tournamentId → 400 Bad Request { "status": 400, "error": "Validation", "message": "El filtro tournamentId es obligatorio.", "details": [] } |

#### 3.11.1 Mis batallas con turno (OD2-130)

**Resource:** /players/me/battles — **Description:** Batallas de todos sus torneos en las que le toca lanzar al jugador autenticado (indicador de turno). Devuelve las batallas Pending de torneos InProgress en las que el jugador es uno de los dos participantes y tiene el turno: quien tiene playsFirst si la cantidad de turnos es par y el otro si es impar, la misma regla que `Battle.CurrentParticipant`. Quedan afuera el turno del rival, las batallas ajenas aunque sean del mismo torneo, las batallas InArbitration, Finished o Cancelled y los torneos que no están InProgress; un torneo Suspendido queda afuera porque en él no se puede lanzar (foro del 15/10). Es una colección bajo /players/me y no un filtro de GET /battles porque /battles exige tournamentId (1.7) y esta consulta cruza torneos; el jugador sale de la sesión, como en el repertorio (3.3). La lista indica que hay un turno, no que el jugador tenga una skill válida para lanzar: las reglas del lanzamiento siguen siendo las de 3.12. Orden: tournamentId, round e id ascendentes. Cada GET relee el estado guardado: después de un lanzamiento la batalla pasa a la lista del rival, y después del octavo turno sale de las dos.

**Tabla 3-11.1.** Recurso Mis batallas con turno: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **GET** /players/me/battles?myTurn=true — Batallas con turno propio. **Roles:** Jugador | |
| Headers: Authorization (token sin Bearer).<br>Query: myTurn (bool, opcional; ausente equivale a true; solo admite true, sin distinguir mayúsculas). No admite playerId: el jugador sale de la sesión.<br>Body: — | **200 OK:** array, vacío si no hay ninguna (también si el jugador no tiene torneos). [ { "id": int, "tournamentId": int, "tournamentName": string, "round": int, "opponent": { "playerId": int, "nickname": string } } ]. round es el número de ronda; id sirve para GET /battles/{id}. Headers Cache-Control: no-store, no-cache y Pragma: no-cache.<br>**400 Validation:** myTurn=false ("Esta consulta solo admite myTurn=true."), vacío, no booleano o repetido ("myTurn debe contener un único booleano válido."), o se envió playerId.<br>**401:** token ausente o inválido.<br>**403:** el usuario no tiene rol Player.<br>401 y 403 se resuelven antes de validar la query.<br>**500:** error no previsto. |

**Ejemplo real (Newman, 2026-11-13, carpeta `player-turn-battles (OD2-130)`, API Release contra SQL Server).** GET {{baseUrl}}/players/me/battles?myTurn=true con el token de un jugador con turno en dos torneos → **200 OK** con las batallas 5 y 7, de los torneos 3 y 4, cada una con su rival. Después de que el jugador lanzó en la 5, su siguiente GET devolvió solo la 7 y el del rival incluyó la 5; después del octavo turno la 5 no apareció para ninguno. GET {{baseUrl}}/players/me/battles?myTurn=false → **400 Bad Request** { "status": 400, "error": "Validation", "message": "Esta consulta solo admite myTurn=true.", "details": [] }.

Resultado: **89 solicitudes y 206 aserciones correctas**.

### 3.12 Turnos (lanzar skill)

**Resource:** /battles/{battleId}/turns — **Description:** Lanzamiento de una skill por un participante. 8 turnos alternados (4 por jugador), empieza quien tiene playsFirst; la skill debe estar en el repertorio y no repetirse en la batalla; las obligatorias se fuerzan cuando las pendientes igualan los turnos restantes. El 8.º lanzamiento pasa la batalla a InArbitration. Lanzar crea un BattleTurn: POST sobre la colección de turnos de la batalla, no POST /battles/{id}/throw. Cada rechazo indica su motivo (1.8): 409 si choca con el estado de la batalla, 403 si quien lanza no participa (recurso ajeno, igual que en el resto de la API). Si el torneo está Suspendido, el participante a quien le toca lanzar recibe 409 `TournamentSuspended` después de validar la participación y el turno, y no se registra el lanzamiento (OD2-110).

**Tabla 3-12.** Recurso Turnos (lanzar skill): endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **POST** /battles/{battleId}/turns — Lanza una skill en el turno del jugador autenticado. **Roles:** Jugador (participante de la batalla) |
| Headers: Authorization, Content-Type: application/json<br>Path: battleId (int, obligatorio)<br>Body: { "skillId": int (obligatorio) } | 201 Created Turno registrado; es la salida que pide la letra: número de turno, estado de la batalla y a quién le toca. Si es el 8.º, la batalla pasa a InArbitration y nextPlayerId es null. Sin header Location: el turno no es un recurso direccionable propio, la secuencia de turnos se consulta en el detalle de la batalla (1.7). Body: { "turnNumber", "playerId", "skillId", "battleStatus", "nextPlayerId" \| null }<br>400 Body vacío, JSON malformado, skillId faltante, nulo o de tipo incorrecto<br>403 No tiene rol Player \| NotBattleParticipant (el jugador no participa de la batalla)<br>404 BattleNotFound (la batalla no existe) o battleId no numérico<br>409 BattleNotPending (la batalla no está Pending, p. ej. un 9.º lanzamiento) \| NotYourTurn \| TournamentSuspended (el torneo está Suspendido; se valida después de la participación y el turno) \| SkillNotInRepertoire (skill inexistente o no declarada) \| SkillAlreadyUsedInBattle (el mismo jugador ya la lanzó; el rival sí puede repetirla) \| MandatorySkillRequired (le quedan tantas obligatorias pendientes como turnos)<br>401 sin token o token inválido · 500 error no previsto |
| **Ejemplo real:** POST /api/v1/battles/1/turns con { "skillId": 55, "foo": "bar" } (el campo redundante se ignora) → 201 { "turnNumber": 1, "playerId": 42, "skillId": 55, "battleStatus": "Pending", "nextPlayerId": 45 }. Con una obligatoria pendiente en el último turno, { "skillId": 58 } → 409 { "status": 409, "error": "MandatorySkillRequired", "message": "Al jugador 42 le quedan tantas obligatorias pendientes como turnos: debe lanzar una de las skills 54.", "details": [] }. |

### 3.13 Fallo de la batalla

**Resource:** /battles/{battleId}/verdict — **Description:** Resolución por el organizador del torneo: designa ganador y comenta (10–500). Batallas InArbitration o Pending: el abandono no lo declara el jugador ni lo detecta el sistema, lo registra el Organizador fallando la batalla Pending a favor del rival (foro, 18/09). Actualiza el ELO de ambos con el `IEloCalculator` inyectado y el K vigente de la regla del torneo al momento de fallar (Ob2, 2; `Calculate(winnerElo, loserElo, kFactor)`), pasa la batalla a Finished y la inscripción del perdedor a Eliminated. Ganadas y perdidas no se guardan aparte: el ranking (3.14) las cuenta a partir del ganador de cada batalla Finished. Sub-recurso singular creado una sola vez con POST. Se prefirió a PUT /battles/{id} con { "winnerId" } porque el fallo tiene datos propios (comentario, fecha) y efectos más allá de la batalla (ELO, inscripción). Un segundo POST responde 409. Si el torneo está Suspendido, el Organizador dueño recibe 409 `TournamentSuspended` después de la autorización, y no se aplica ELO ni se elimina al perdedor (OD2-110).

**Tabla 3-13.** Recurso Fallo de la batalla: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **POST** /battles/{battleId}/verdict — Falla la batalla. **Roles:** Organizador (del torneo) |
| Headers: Authorization, Content-Type: application/json<br>Path: battleId (int, obligatorio)<br>Body: { "winnerId": int (obligatorio, id del jugador ganador), "comment": string 10–500 sin contar espacios al inicio y al final (obligatorio) } | 200 OK Batalla finalizada y ELO actualizado. Sin header Location: el fallo se consulta en el detalle de la batalla (1.7). Body: { "id", "status": "Finished", "finishedAt", "verdictComment", "participants": [ { "playerId", "nickname", "isWinner", "eloBefore", "eloAfter" } ] }<br>400 Body vacío, JSON malformado, winnerId faltante, nulo o de tipo incorrecto, comentario faltante, de tipo incorrecto o fuera de 10–500<br>403 No tiene rol Organizer \| NotTournamentOrganizer (no organiza el torneo de esta batalla)<br>404 BattleNotFound (la batalla no existe) o battleId no numérico<br>409 TournamentSuspended (el torneo está Suspendido; se valida después de la autorización, antes de tocar la batalla) \| BattleNotResolvable (está Finished o Cancelled, p. ej. un segundo fallo) \| WinnerNotAParticipant (el ganador no juega esta batalla)<br>401 sin token o token inválido · 500 error no previsto |
| **Ejemplo real:** POST /api/v1/battles/3/verdict con { "winnerId": 55, "comment": "El jugador ganó por mejor ejecución del aura.", "foo": "bar" } (el campo redundante se ignora) → 200 { "id": 3, "status": "Finished", "finishedAt": "2026-10-06T18:48:51.431831Z", "verdictComment": "El jugador ganó por mejor ejecución del aura.", "participants": [ { "playerId": 52, "nickname": "bp1ec81909224ae", "isWinner": false, "eloBefore": 1200, "eloAfter": 1184 }, { "playerId": 55, "nickname": "bp4ec81909224ae", "isWinner": true, "eloBefore": 1200, "eloAfter": 1216 } ] }. Repetir el fallo → 409 { "status": 409, "error": "BattleNotResolvable", "message": "Solo se puede fallar una batalla Pendiente o En arbitraje; la batalla 3 está Finished.", "details": [] }. |

**K vigente e historia (OD2-102).** Cambiar el K no recalcula batallas Finished: cada participante conserva `eloBefore` y `eloAfter` del fallo. Con K = 0, ambos ELO permanecen iguales y `eloDelta` vale 0; igualmente se guardan el ganador, el fallo y la eliminación, y el ranking cuenta una victoria y una derrota. Por ejemplo, con dos ELO 1200 y K = 48 el fallo deja 1224/1176; si luego se cambia K a 0, ese resultado se conserva y las siguientes batallas se resuelven sin variación de ELO.

### 3.14 Ranking

**Resource:** /ranking — **Description:** Ranking público de jugadores ordenados por ELO descendente, con desempate por `Player.Id` ascendente y posiciones consecutivas. Es una vista calculada, sin contadores persistidos de victorias o derrotas.

Se incluyen únicamente usuarios activos con rol Player. Las estadísticas se calculan a partir de batallas Finished, sin duplicar batallas por identificador. El parámetro `tournamentId` limita los jugadores a quienes tengan inscripciones Accepted o Eliminated en ese torneo, excluyendo las Cancelled; si un jugador tiene varias inscripciones válidas, aparece una sola vez. El ELO y las estadísticas siguen siendo globales.

**Tabla 3-14.** Recurso Ranking: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **GET** /ranking — Consulta el ranking. **Roles:** Público, sin autenticación. | |
| Headers: —.<br>Query: `top` (int > 0, opcional, por defecto 10), `tournamentId` (int, opcional). Sin body. | **200 OK:** array de `{ "position": int, "nickname": string, "elo": int, "battlesWon": int, "battlesLost": int }`, con un máximo de `top` elementos.<br>**400 Validation:** `top` no numérico o menor o igual a cero; `tournamentId` con formato inválido.<br>**404 TournamentNotFound:** torneo inexistente.<br>**500:** error no previsto. |

**Ejemplo real (Postman, 2026-10-08).**

Request: `GET {{baseUrl}}/ranking?tournamentId=8`, sin token.

Response: **200 OK**, después de resolver las tres batallas del torneo.

| Posición | Nickname | ELO | Ganadas | Perdidas |
|---|---|---|---|---|
| 1 | fp1lj97bd81v4 | 1232 | 2 | 0 |
| 2 | fp2lj97bd81v4 | 1200 | 1 | 1 |
| 3 | fp3lj97bd81v4 | 1184 | 0 | 1 |
| 4 | fp4lj97bd81v4 | 1184 | 0 | 1 |

El resultado confirma el orden por ELO, el desempate determinístico y las estadísticas calculadas desde las batallas finalizadas.

### 3.15 Reglas de ELO

**Resource:** /elo-rules — **Description:** Reglas de cálculo de ELO (Ob2, 2). Cada regla es un dato con nombre y factor K que el Administrador crea y modifica en ejecución; la fórmula sigue detrás de `IEloCalculator`, que es el punto de extensión (bitácora del 2026-10-21, D1). Todos los endpoints son solo para el Administrador, que es quien asigna la regla al dar de alta un torneo. La base trae precargada la regla **Estándar** con K = 32 (la del Ob1), también en la base vacía. Esa regla puede renombrarse y cambiar de K igual que cualquier otra (foro del 20/10); no se repone ni se fija en 32 después de modificarla. La asignación a torneos y el uso del K vigente se describen en 3.6 y 3.13.

No hay `DELETE`: la letra pide alta y modificación, y una regla en uso por torneos no se puede borrar sin dejarlos sin cálculo (supuesto de `aclaraciones-foro-ob2.md`). El nombre se guarda sin espacios al inicio y al final, el largo se valida sobre el texto recortado y es único sin distinguir mayúsculas ("Estándar" y "estándar" chocan). `kFactor` es obligatorio en el DTO y no en el dominio, porque 0 es un K válido y el dominio no distingue un 0 de un campo faltante.

**Tabla 3-15.** Recurso Reglas de ELO: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **GET** /elo-rules — Lista las reglas. **Roles:** Administrador |
| Headers: Authorization | 200 OK Listado (incluye la regla precargada con su nombre y K actuales). [ { "id": int, "name": string, "kFactor": int } ]<br>403 No es Administrator<br>401 sin token o token inválido · 500 error no previsto |
| **GET** /elo-rules/{id} — Obtiene una regla. **Roles:** Administrador |
| Headers: Authorization<br>Path: id (int, obligatorio) | 200 OK { "id", "name", "kFactor" }<br>403 No es Administrator<br>404 EloRuleNotFound: la regla no existe<br>401 sin token o token inválido · 500 error no previsto |
| **POST** /elo-rules — Crea una regla. **Roles:** Administrador |
| Headers: Authorization, Content-Type: application/json<br>Body: { "name": string 3–30, único, "kFactor": int 0–64 } (los dos obligatorios; las propiedades adicionales se ignoran) | 201 Created Header Location: /api/v1/elo-rules/{id}. Body: { "id", "name", "kFactor" }<br>400 Validation: nombre faltante, nulo o fuera de 3–30; kFactor faltante, nulo o fuera de 0–64; JSON malformado o tipo incorrecto<br>403 No es Administrator<br>409 EloRuleNameAlreadyExists: el nombre ya pertenece a otra regla<br>401 sin token o token inválido · 500 error no previsto |
| **PUT** /elo-rules/{id} — Reemplaza el nombre y el K de una regla. **Roles:** Administrador |
| Headers: Authorization, Content-Type: application/json<br>Path: id (int, obligatorio)<br>Body: { "name", "kFactor" } con las mismas reglas que el POST. Conservar el nombre propio no es conflicto: la unicidad excluye a la regla | 200 OK Regla modificada. { "id", "name", "kFactor" }<br>400 Validation: mismos casos que el POST<br>403 No es Administrator<br>404 EloRuleNotFound: la regla no existe<br>409 EloRuleNameAlreadyExists: el nombre pertenece a otra regla<br>401 sin token o token inválido · 500 error no previsto |
| **Ejemplo real** (API local, 2026-10-21, después de la carpeta elo-rules de Postman). Request: POST {{baseUrl}}/elo-rules con Authorization: <token del administrador> y { "name": "Torneo relampago", "kFactor": 48 }<br>Response: 201 Created con header Location: http://localhost:5193/api/v1/elo-rules/4<br>{ "id": 4, "name": "Torneo relampago", "kFactor": 48 }<br>El mismo nombre en mayúsculas responde 409 Conflict: { "status": 409, "error": "EloRuleNameAlreadyExists", "message": "Ya existe una regla de ELO con el nombre 'TORNEO RELAMPAGO'.", "details": [] }. GET {{baseUrl}}/elo-rules/1 → 200 OK { "id": 1, "name": "Estándar", "kFactor": 32 } |

### 3.16 Importadores de skills

**Resource:** /skill-importers — **Description:** Importación de skills al catálogo mediante plugins (Ob2, 3). Cada dll de `Plugins/` aporta importadores que declaran su nombre y sus parámetros; el menú y el formulario del front se arman con el `GET`, así que un importador nuevo no cambia ni la API ni la pantalla. Una dll copiada con la API corriendo aparece en el pedido siguiente (bitácora del 2026-10-31, D4). Ambos endpoints son solo para el Administrador.

La importación **no es todo o nada**: cada skill pasa por las validaciones del alta de 3.5, incluido el código duplicado contra el catálogo y dentro de la misma fuente, y se confirma en su propia transacción junto con su registro de auditoría, que nombra al importador. Las aceptadas quedan activas. Las rechazadas no dejan nada y se informan con su motivo. `position` cuenta desde 1 en el orden de la fuente; `code` es el texto que trajo el importador y puede ser `null`. La categoría se reconoce solo por su nombre, sin distinguir mayúsculas, y la dificultad solo si es un entero: otro texto se rechaza con el motivo del campo faltante.

**Una fuente ilegible responde 400** (`SkillImportSourceUnreadable`): lo que hay que corregir es el argumento enviado, y no hay un estado del sistema que cambiar (bitácora del 2026-11-06). Un fallo que no es un rechazo (conexión, commit, error interno del importador) corta la importación con 500: la skill en curso se revierte y las anteriores quedan confirmadas.

**Importadores entregados** (OD2-106, bitácora del 2026-11-09). Dos plugins, cada uno en su assembly y sin referencia desde la WebApi: `JSON` (`FarmeORT.SkillImporters.Json.dll`) y `XML` (`FarmeORT.SkillImporters.Xml.dll`). Los dos declaran un único parámetro obligatorio de texto, `path`: la ruta del archivo **en el servidor**, que se abre como archivo y nunca como URL. Traducen sin validar: un campo que falta llega en `null` y lo rechaza el alta con su motivo. Ejemplos con skills válidas, inválidas y duplicadas en `Datos/importacion/`.

- **JSON:** una lista en la raíz, con un objeto por skill y los campos `code`, `name`, `description`, `category` y `difficulty`; los nombres de campo no distinguen mayúsculas. La dificultad puede ir como número o como texto. Un valor que no es texto ni número (lista, objeto, booleano o `null`) cuenta como faltante, y un elemento de la lista que no es un objeto llega como una skill sin datos.
- **XML:** raíz `<skills>`, con un `<skill>` por skill y los mismos campos como elementos hijos (`<code>`, `<name>`…), que distinguen mayúsculas como en todo XML. Se respeta la codificación que declara el archivo. Un archivo con DTD se rechaza, para que no pueda traer entidades externas.
- **Fuente ilegible (400):** el archivo no existe, la ruta es una carpeta o tiene caracteres inválidos, el contenido no es JSON o XML válido, o la raíz no es la esperada.

**Tabla 3-16.** Recurso Importadores de skills: endpoints, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **GET** /skill-importers — Lista los importadores instalados. **Roles:** Administrador |
| Headers: Authorization | 200 OK Listado, vacío si no hay plugins. [ { "name": string, "parameters": [ { "name": string, "label": string, "type": "Text", "required": bool } ] } ]<br>403 No es Administrator<br>401 sin token o token inválido · 500 error no previsto |
| **POST** /skill-importers/{name}/imports — Importa skills con un importador. **Roles:** Administrador |
| Headers: Authorization, Content-Type: application/json<br>Path: name (string, obligatorio, exacto, como lo devuelve el GET)<br>Body: { "arguments": { "<parámetro>": string } }. Los argumentos que el importador no declara se ignoran; uno en null equivale a no enviarlo. En los importadores `JSON` y `XML`, `path` es una ruta en el servidor (supuesto de `aclaraciones-foro-ob2.md`) | 200 OK También si se rechazaron todas. { "imported": int, "rejected": [ { "position": int, "code": string \| null, "reason": string } ] }<br>400 Validation: falta un argumento obligatorio o está en blanco; JSON malformado o argumento de tipo incorrecto<br>400 SkillImportSourceUnreadable: el importador no pudo leer la fuente (no existe o está mal formada)<br>403 No es Administrator<br>404 SkillImporterNotFound: no hay un importador con ese nombre<br>401 sin token o token inválido · 500 error no previsto |
| **Ejemplo real** (API publicada contra SQL Server LocalDB con la base con datos, 2026-11-09). GET {{baseUrl}}/skill-importers → 200 OK [ { "name": "JSON", "parameters": [ { "name": "path", "label": "Ruta del archivo JSON en el servidor", "type": "Text", "required": true } ] }, { "name": "XML", "parameters": [ { "name": "path", "label": "Ruta del archivo XML en el servidor", "type": "Text", "required": true } ] } ]<br>Request: POST {{baseUrl}}/skill-importers/JSON/imports con Authorization: <token del administrador> y { "arguments": { "path": "C:/<repo>/Datos/importacion/skills.json" } }<br>Response: 200 OK { "imported": 4, "rejected": [ { "position": 5, "code": "JS", "reason": "El código de la skill debe tener entre 5 y 20 caracteres." }, { "position": 6, "code": "JSON-05", "reason": "El código de la skill debe ser alfanumérico, sin espacios ni símbolos." }, { "position": 7, "code": "JSON06", "reason": "El nombre de la skill debe tener entre 3 y 40 caracteres." }, { "position": 8, "code": "JSON07", "reason": "La descripción de la skill debe tener entre 20 y 300 caracteres." }, { "position": 9, "code": "JSON08", "reason": "La categoría de la skill es requerida: Gestual, Vocal, Baile o Meme." }, { "position": 10, "code": "JSON09", "reason": "La dificultad de la skill debe ser un entero entre 1 y 5." }, { "position": 11, "code": "JSON10", "reason": "La dificultad de la skill debe ser un entero entre 1 y 5." }, { "position": 12, "code": "JSON01", "reason": "Ya existe una skill con el código 'JSON01'." }, { "position": 13, "code": "aura01", "reason": "Ya existe una skill con el código 'aura01'." } ] }<br>Con una ruta inexistente responde 400 Bad Request: { "status": 400, "error": "SkillImportSourceUnreadable", "message": "El importador 'XML' no pudo leer la fuente: El archivo no existe o no se puede abrir.", "details": [] }. Con el archivo JSON en el importador `XML`: "El importador 'XML' no pudo leer la fuente: El archivo no es un XML válido." |

### 3.17 Registro de auditoría

La auditoría se escribe dentro de la transacción de cada operación. Cada evento conserva tipo e ID de entidad, fecha y hora UTC, ID y nickname históricos del actor autenticado y una descripción. Las modificaciones incluyen únicamente valores que cambiaron. Los rechazos, las solicitudes redundantes y las rondas posteriores al inicio carecen de evento propio.

| Operación | Responsable | Evento | Verificación |
|---|---|---|---|
| Alta manual de skill | Administrador autenticado | Código de la skill creada | API, SQLite y SQL Server |
| Edición de skill | Administrador autenticado | Antes y después de Código, Nombre, Descripción, Categoría o Dificultad cuando cambian | API, SQLite y SQL Server |
| Activar o desactivar skill | Administrador autenticado | Activa → Inactiva o Inactiva → Activa | API, SQLite y SQL Server |
| Importar skill (OD2-105) | Administrador autenticado | Un alta por ítem exitoso con nombre del importador | Regresión de importación en la suite |
| Alta de torneo | Administrador autenticado | Código e ID persistido del torneo | API, SQLite y SQL Server |
| Edición de torneo | Administrador autenticado | Antes y después por campo. La reasignación ELO identifica las dos reglas por nombre e ID; la de Organizador incluye nickname e ID de ambos, aun si el anterior fue dado de baja | API, SQLite y regresión HTTP en SQL Server |
| Primera ronda | Organizador dueño autenticado | Abierto → En curso | API, SQLite y SQL Server |
| Finalización | Organizador dueño autenticado | En curso → Finalizado | API, SQLite y SQL Server |
| Suspensión (OD2-109) | Organizador dueño autenticado | En curso → Suspendido, más el motivo: "Se cambió el estado del torneo: En curso → Suspendido. Motivo: …." (el motivo se cita con un solo punto final aunque se haya escrito con punto; OD2-160) | Servicio y API |
| Reanudación (OD2-109) | Organizador dueño autenticado | Suspendido → En curso | Servicio y API |
| Cancelación | Administrador autenticado | Estado anterior → Cancelado (también Suspendido → Cancelado, sin repetir el motivo) | API, SQLite y SQL Server |
| Cambiar obligatorias | Organizador dueño autenticado | Códigos antes → después; conjunto vacío: ninguna. Sin evento si el conjunto no cambia | HTTP, SQLite y SQL Server en la corrección de PR #57 |

La evidencia SQLite fuerza un fallo al guardar auditoría después del guardado de negocio y comprueba rollback de alta, edición y actividad de skills, y de alta, edición, cancelación, finalización y primera ronda de torneos. SQL Server verificó en 113-C dos fallos específicos de auditoría, en edición de skill y cancelación de torneo. La corrección de PR #57 agrega evidencia HTTP, SQLite y SQL Server de obligatorias, incluidos cambios efectivos, solicitudes idénticas/reordenadas y rollback de la lista cuando falla el INSERT de auditoría. Los recorridos de Postman comprueban el contrato HTTP y los resultados de negocio. [Cierre y evidencia](bitacora-de-diseno.md#2026-11-07--cierre-de-auditoría-de-skills-y-torneos-od2-113-c).

La consulta y la pantalla corresponden a OD2-114 y OD2-115. [Secuencia representativa de obligatorias](diagramas/secuencia-auditoria-torneo.png).

### 3.18 Consulta de auditoría (OD2-114)

**Resource:** /audit-logs — **Description:** Consulta de los registros de una entidad en un rango de fecha y hora. La consulta devuelve una lista ordenada por fecha y está reservada al Administrador. [OD2-114](https://manuelgarciaconde.atlassian.net/browse/OD2-114).

**Tabla 3-17.** Recurso Auditoría: endpoint, parámetros y responses

| **Request** | **Responses (cuerpo de error: cap. 2)** |
|---|---|
| **GET** /audit-logs — Consulta el historial de una entidad. **Roles:** Administrador (`Administrator`) | |
| Header `Authorization` con el token de sesión, sin `Bearer`.<br>Query: `entityName` (`Skill` \| `Tournament`), `entityId` (entero positivo, obligatorio provisionalmente), `from` y `to` (fecha y hora ISO 8601). Los cuatro filtros son obligatorios según el criterio operativo de Jira. Sin body. | **200 OK** Array de registros con `id`, `occurredAt`, `entityName`, `entityId`, `description` y `responsibleUser`. Si no hay coincidencias, devuelve `[]`.<br>**400 Validation** Filtro faltante, vacío o inválido. Incluye un `entityName` distinto de `Skill` o `Tournament`, un `entityId` que no sea un entero positivo, una fecha inválida según las reglas de abajo o `from >= to`.<br>**401 Unauthorized** Token ausente o inválido.<br>**403 Forbidden** Token válido de un usuario con otro rol.<br>**500** Error no previsto. |

**[PENDIENTE DE CONFIRMACIÓN DOCENTE]** `entityId` es obligatorio en la API por acuerdo con JMC, según el criterio de OD2-114. Su omisión y su envío vacío responden `400 Validation`. OD2-89 registra la pregunta al foro de Aulas. [OD2-114](https://manuelgarciaconde.atlassian.net/browse/OD2-114), [OD2-89](https://manuelgarciaconde.atlassian.net/browse/OD2-89).

**Convenciones verificadas.** `AuditLogger` obtiene el instante en UTC de `TimeProvider` y el registro lo conserva en UTC. D11 vincula la consulta con la zona de `TimeProvider`. La consulta de inscripciones ya usa `TimeProvider.LocalTimeZone` para sus filtros por día y devuelve `registeredAt` en UTC (§3.8). El ranking fija un desempate por ID ascendente (§3.14). [OD2-112](https://manuelgarciaconde.atlassian.net/browse/OD2-112), [bitácora de diseño](bitacora-de-diseno.md#od2-112-review-responsable).

**Semántica de la consulta.**

- `from` y `to` se reciben como fecha y hora local ISO 8601 en `TimeProvider.LocalTimeZone`, con formato `yyyy-MM-ddTHH:mm`, segundos opcionales y, si hay fracción de segundo, de uno a siete dígitos. El formato se interpreta de forma independiente de la cultura. Los valores con `Z` o desplazamiento explícito devuelven `400 Validation`. El mismo rechazo aplica a una hora local ambigua, inexistente o fuera del rango representable al convertirla a UTC.
- Se convierten ambos límites a UTC, se verifica `from < to` y se aplica el intervalo semiabierto `from <= occurredAt < to`. Se incluye el límite inferior y se excluye el superior.
- Se ordena por instante descendente (más reciente primero). Si dos registros tienen el mismo instante, se ordenan por `id` ascendente. `occurredAt` se devuelve en ISO 8601 en la zona de `TimeProvider`, con el desplazamiento UTC correspondiente a ese instante.
- `entityName` usa el nombre exacto del tipo guardado (`Skill` o `Tournament`). El par `entityName` y `entityId` se compara con los valores históricos del registro. `id` y `entityId` son enteros. `description` y `responsibleUser` son textos y este último contiene el nickname guardado al registrar el evento. Una consulta válida sin registros coincidentes devuelve `200 OK` con `[]`, incluso si el ID consultado carece de historial.

**Ejemplos de contrato.** Para una instancia cuya zona de `TimeProvider` es `America/Montevideo`, `GET /api/v1/audit-logs?entityName=Tournament&entityId=12345&from=2026-10-23T08:00&to=2026-10-23T10:00` con un token de Administrador devuelve `200 OK`. El ejemplo incluye un empate y un registro en el límite inferior.

```json
[
  {
    "id": 102,
    "occurredAt": "2026-10-23T09:15:00-03:00",
    "entityName": "Tournament",
    "entityId": 12345,
    "description": "Cambió el nombre del torneo de 'Copa Aura' a 'Copa de Primavera'.",
    "responsibleUser": "AdminAura"
  },
  {
    "id": 103,
    "occurredAt": "2026-10-23T09:15:00-03:00",
    "entityName": "Tournament",
    "entityId": 12345,
    "description": "El torneo pasó de Abierto a En curso.",
    "responsibleUser": "OrganizadorAura"
  },
  {
    "id": 101,
    "occurredAt": "2026-10-23T08:00:00-03:00",
    "entityName": "Tournament",
    "entityId": 12345,
    "description": "Se creó el torneo 'AURA2026'.",
    "responsibleUser": "AdminAura"
  }
]
```

Con esos mismos registros, `GET /api/v1/audit-logs?entityName=Tournament&entityId=12345&from=2026-10-23T07:00&to=2026-10-23T08:00` con el mismo token devuelve `200 OK` y `[]`. El registro de las `08:00` cae en el límite superior, que se excluye.

| **Caso** | **Respuesta JSON** |
|---|---|
| Token de Administrador y `from` igual a `to` | `{"status":400,"error":"Validation","message":"La fecha 'from' debe ser anterior a la fecha 'to'.","details":[]}` |
| Filtros válidos y sin header `Authorization` | `{"status":401,"error":"Unauthorized","message":"La sesión es inválida.","details":[]}` |
| Filtros válidos y token de Organizador | `{"status":403,"error":"Forbidden","message":"No tiene permisos para realizar esta acción.","details":[]}` |

La carpeta `audit-logs` de Postman se verificó con Newman contra una API local con SQL Server aislado y zona controlada. Ejecutó 35 solicitudes y 78 aserciones sin fallos, con consultas que devuelven resultados o un array vacío y rechazos `400`, `401` y `403`.

## 4. Referencias bibliográficas

[1] R. T. Fielding, "Architectural Styles and the Design of Network-based Software Architectures," Ph.D. dissertation, Univ. of California, Irvine, CA, USA, 2000.

[2] Microsoft, "RESTful web API design," Azure Architecture Center. [Online]. Available: https://learn.microsoft.com/azure/architecture/best-practices/api-design. [Accessed: **[COMPLETAR]**].

[3] Spotify, "Web API Reference." [Online]. Available: https://developer.spotify.com/documentation/web-api/reference/. [Accessed: **[COMPLETAR]**].

[4] Apigee, "Web API Design: The Missing Link," Google Cloud, 2018.

[5] R. Fielding, M. Nottingham, and J. Reschke, Eds., "HTTP Semantics," RFC 9110, IETF, Jun. 2022.

[6] Universidad ORT Uruguay, "Clase 1 - API," Diseño de Aplicaciones 2, Facultad de Ingeniería, 2026.

[7] Universidad ORT Uruguay, "Obligatorio 1 — Diseño de Aplicaciones 2 (ObligatorioDA2_2026.2)," 2026.
