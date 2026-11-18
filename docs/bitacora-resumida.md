# Bitácora de decisiones de diseño (resumen para la entrega)

Este resumen reúne las decisiones con más impacto en la estructura, la mantenibilidad, la extensibilidad y la testeabilidad de FarmeORT: las entradas 1 a 8 son del Obligatorio 1 y las 9 a 15, del Obligatorio 2. Sale de `bitacora-de-diseno.md`, que conserva el registro completo con fechas y evidencia detallada. Cada entrada indica qué propuso una herramienta de IA y qué se aceptó, se rechazó o se modificó. El capítulo 8 del PDF del Obligatorio 2 resume las del Obligatorio 2 en una tabla.

---

## 1. Capas en assemblies e inversión de dependencias

**Problema.** La letra exige independencia de librerías: cada paquete lógico en su propio assembly y las implementaciones detrás de interfaces.

**Alternativas.** (a) Un único proyecto WebApi con carpetas por capa, separadas solo por namespace. (b) Un assembly por paquete lógico, con la dirección de dependencias fija.

**Decisión y justificación.** (b), con ocho assemblies: `WebApi`, `Domain`, `IBusinessLogic`, `BusinessLogic`, `IDataAccess`, `DataAccess`, `Models` y `Exceptions`. Los controllers solo conocen las interfaces de `IBusinessLogic`. `WebApi` referencia las implementaciones únicamente para registrarlas en `Program.cs`, y nadie referencia a `WebApi`. Con carpetas, nada impide que un controller use un repositorio concreto: la regla dependería de la disciplina del equipo y no del compilador. Como cada capa depende de interfaces, se prueba con Moq sin levantar la base, y pasar de repositorios en memoria a EF Core solo tocó `Program.cs`.

**Conceptos del curso.** Inversión de dependencias (DIP), inyección por interfaz, independencia de librerías.

**Evidencia.** PR #1; diagramas de paquetes y de componentes; `InMemoryApiFactory`, que en los tests de integración cambia los repositorios EF por los en memoria.

**Uso de IA.** Claude Code propuso esta división y armó el esqueleto. El equipo lo aceptó sin cambios.

---

## 2. El agregado `Tournament` y las reglas en el dominio

**Problema.** Las reglas centrales de la letra relacionan un torneo con todas sus partes: cupo e inscripción repetida (1.5), rondas (2.5), turnos y skills obligatorias (1.8), fallo (1.9) y cascada de la cancelación (2.3). Había que decidir dónde viven y cómo se persisten.

**Alternativas.** (a) Reglas en los servicios, con un repositorio por entidad; un primer intento de 1.5 agregaba un `IRegistrationRepository`. (b) `Tournament` como raíz de un agregado con inscripciones, rondas y batallas, las reglas en las entidades y un único repositorio.

**Decisión y justificación.** (b). `Tournament.Register`, `AddRound`, `Finish` y `Cancel`, y `Battle.Cast` y `Resolve`, validan todo antes de modificar: un rechazo no deja el agregado a medias, y cada regla se prueba sin mocks. El servicio busca el torneo, le pasa lo que la entidad no conoce (el repertorio del jugador, el cálculo de ELO) y lo guarda. Con un repositorio por entidad, lo mismo se guardaría por dos caminos que pueden desincronizarse. `Battle.Cancel()` es `internal` porque, según la letra, solo la cancelación del torneo cancela una batalla.

**Conceptos del curso.** Agregados y consistencia, modelo rico frente a anémico, Information Expert (GRASP), encapsulamiento.

**Evidencia.** Modelo de dominio y diagramas de secuencia de inscripción, rondas, lanzar skill y fallar batalla; `TournamentRegistrationTests`, `TournamentRoundTests`, `BattleCastTests` y `BattleVerdictTests`.

**Uso de IA.** Claude Code generó el modelo inicial, y el equipo propuso `Registration` como clase de asociación. En 1.5, Claude propuso descartar el repositorio paralelo y llevar las reglas al agregado; luego, que reinscribirse cree una inscripción nueva obligó a quitar la clase de asociación, que admite una sola instancia por par jugador–torneo. Antes de la entrega, Claude detectó que cancelar un torneo no cancelaba sus batallas; la corrección quedó en el agregado.

---

## 3. Puntos de extensión: ELO, emparejamiento y estadísticas

**Problema.** 1.10 exige que una regla de ELO nueva no modifique el código que finaliza la batalla, y 2.5 pide un emparejamiento determinístico. El fallo vive en `Battle`, pero `Domain` no puede referenciar `IEloCalculator`, que está en `IBusinessLogic`.

**Alternativas.** Para el ELO: (a) que `Domain` dependa de `IEloCalculator`, invirtiendo la dirección de dependencias; (b) que el servicio calcule los ELO nuevos; (c) que `Battle.Resolve` reciba la función de cálculo. Para el emparejamiento: resolverlo en `RoundService` o detrás de una interfaz. Para las ganadas y perdidas del ranking: contadores en `User` o derivarlas de las batallas.

**Decisión y justificación.** (c). `BattleService` recibe `IEloCalculator` inyectado y le pasa `Calculate` a `Resolve`. Con (b), el servicio tendría que averiguar quién perdió antes de que la batalla valide al ganador, duplicando esa regla. El emparejamiento es una Strategy (`EloPairingStrategy` ordena por ELO, desempata por id y enfrenta al primero con el último). `BattleFactory` elige quién empieza, con el azar del empate aislado en `IRandomChoice` para poder testearlo. Las ganadas y perdidas se derivan de las batallas Finalizadas, porque los contadores duplicarían datos. En todos los casos, una regla nueva es una clase nueva registrada en `Program.cs`.

**Conceptos del curso.** Strategy, Factory, principio abierto/cerrado (OCP), DIP, datos derivados frente a redundantes.

**Evidencia.** Diagrama de clases de los puntos de extensión; `BattleServiceTests`, que verifica con `IEloCalculator` mockeado que el cálculo recibe los ELO previos; tests de emparejamiento con 4 y 8 jugadores.

**Uso de IA.** Claude Code propuso pasar el cálculo como función y derivar las ganadas y perdidas, y Manuel aceptó esto último en lugar de agregar contadores. Ciapessoni diseñó el emparejamiento y la fábrica con Codex; la revisión eliminó un camino duplicado de finalización. Claude propuso calcular las estadísticas del ranking en una sola pasada y detectó que `EloBefore` se guardaba al crear la batalla, así que la diferencia de ELO podía sumar otro fallo intermedio. Ahora se toma al fallar.

---

## 4. Excepciones de dominio y un único filtro global

**Problema.** Los controllers no pueden tener `try/catch`, pero cada regla rechazada tiene que llegar al cliente con su código HTTP y su motivo, siempre con el mismo cuerpo de error.

**Alternativas.** (a) Cada controller captura y arma la respuesta. (b) Cinco excepciones base, una por código, y un `IExceptionFilter` global que las traduce. Sobre (b): pasar el código `error` como texto o derivarlo del nombre de la clase.

**Decisión y justificación.** (b), con el código derivado del nombre de la clase. Hay una base por código (400, 401, 403, 404 y 409), y el filtro hace pattern matching por tipo, que también reconoce las subclases. Así, una regla nueva es una clase de tres líneas (`TournamentNotOpenException : BusinessRuleException`) que sale como 409 con `error = "TournamentNotOpen"`, sin tocar el filtro ni arriesgar errores de tipeo. El 500 nunca devuelve el mensaje ni la traza. Los errores de binding y de JSON usan el mismo cuerpo `{ status, error, message, details }`.

**Conceptos del curso.** OCP, polimorfismo, separación de responsabilidades, contrato de API consistente.

**Evidencia.** PR #2; `ExceptionFilter` y sus 6 tests, uno por código más el 500 sin filtrar el mensaje original; `InvalidModelStateResponse`; diagrama de clases de WebApi.

**Uso de IA.** Claude Code detectó que el plan interno usaba un cuerpo simplificado (`{ message }`) que contradecía la especificación, y propuso derivar el código del nombre de la clase. El equipo eligió el contrato completo. Claude también detectó que tres casos de Postman (tipo erróneo, body vacío, JSON inválido) rompían el contrato por la respuesta automática de `[ApiController]`.

---

## 5. Autenticación, autorización por rol y contraseñas

**Problema.** 1.1 pide un logout que invalide la sesión, y casi todo depende del rol. Había que elegir el token, dónde autorizar y cómo guardar las contraseñas, que al principio estaban en texto plano.

**Alternativas.** (a) JWT firmado, validado sin estado. (b) Token opaco guardado en el servidor. Para autorizar: chequear el rol en cada acción o usar filtros por atributo. Para las contraseñas: texto plano, un hash de propósito general o el `PasswordHasher` de ASP.NET Core Identity detrás de una interfaz propia.

**Decisión y justificación.** (b): un JWT no se puede invalidar antes de que venza sin una lista de revocados. El token opaco son 32 bytes aleatorios: el logout borra la sesión y el token deja de servir. Hay dos filtros creados con `TypeFilterAttribute`. `AuthenticationFilter` responde 401 si no hay sesión. `AuthorizationFilter(Role)` responde 403 si el rol no coincide y 401 si no encuentra usuario, para fallar cerrado. Un email inexistente y una contraseña incorrecta dan el mismo 401, para no revelar qué emails existen. Las contraseñas pasan por `IPasswordHasher`; `IdentityPasswordHasher` adapta Identity (sal y formato versionado) sin acoplar el dominio a ella, y `User` guarda solo el hash.

**Conceptos del curso.** Aspectos transversales en filtros, mínimo privilegio, fallar cerrado, Adapter, DIP.

**Evidencia.** PR #7; diagrama de clases de WebApi; `AuthenticationFilterTests`, `AuthorizationFilterTests` y `SessionIntegrationTests`; migración `StorePasswordHash`, verificada contra SQL Server sin contraseñas en texto plano.

**Uso de IA.** Las sesiones se implementaron con Codex. En la revisión, Claude Code señaló que faltaba proteger las escrituras de skills, que sin un administrador inicial quedaban inaccesibles, que un campo faltante debía ser 400 y no 401, y que no había que rechazar `Bearer` de forma especial. Todo se incorporó antes del merge. El hash se diseñó con Codex; se descartó mantener compatibilidad con las contraseñas viejas.

---

## 6. Acceso a datos: repositorios por raíz y el agregado persistido entero

**Problema.** Había que definir el acceso a datos antes de tener EF Core, con filtros que después debían traducirse a SQL, y luego mapear el dominio sin llenarlo de detalles de la base.

**Alternativas.** (a) Un `IRepository<T>` genérico o interfaces específicas. (b) Filtros como `Func` o como `Expression`. (c) Un repositorio por entidad, como pedía el ticket de batallas, o uno por raíz de agregado. (d) Ids y setters públicos en el dominio, o constructores privados y propiedades sombra.

**Decisión y justificación.** Interfaces específicas: `ExistsByCode(code, excludeSkillId)` deja escrita en el contrato una regla que un genérico escondería en un predicado suelto. `Expression`, porque EF Core la traduce a SQL sin cambiar la firma, y en los tests con Moq el predicado capturado se aplica a una lista. Un repositorio por raíz: `TournamentRepository` carga el torneo con inscripciones, rondas, batallas y turnos, y lo guarda en un solo `SaveChanges`. Como los repositorios comparten el contexto del request, al fallar una batalla el primer `SaveChanges` guarda en una transacción el ELO de ambos, la eliminación del perdedor y el estado de la batalla. La interfaz pública del dominio no cambió, y el turno actual se deriva de los turnos lanzados en lugar de guardarse como referencia circular.

**Conceptos del curso.** Repository, ISP, DIP, ORM Code First, Fluent API, un repositorio por raíz de agregado.

**Evidencia.** Diagrama de la base de datos y diagrama de clases de DataAccess; migraciones; `TournamentRepositoryTests` y tests de traducción de consultas; colección completa de Postman contra SQL Server Express (477 requests, 1061 aserciones).

**Uso de IA.** Claude Code propuso las interfaces con `Expression` y las convenciones de EF. Detectó que el ticket del repositorio de batallas contradecía el agregado y propuso unirlo con el de torneos; Manuel lo aceptó. Para el filtro por nombre, el plan era confiar en la collation de SQL Server, pero contra la base la versión con `OrdinalIgnoreCase` daba 500. Claude propuso `ToUpper()` de los dos lados, que da el mismo resultado en SQL Server, en Sqlite y en memoria.

---

## 7. Validación en las entidades, DTOs nullables y mapeo en `Models`

**Problema.** Había que decidir dónde viven las reglas de cada atributo, de dónde sale el mensaje que ve el cliente y dónde se convierte el JSON en entidad.

**Alternativas.** Para validar: (a) data annotations en los DTOs; (b) validación en el servicio; (c) setters de la entidad que validan, con DTOs de propiedades nullables. Para el mapeo: el controller, el servicio, AutoMapper o métodos `ToEntity()`/`FromEntity()` en los records de `Models`.

**Decisión y justificación.** (c). Las reglas son del dominio: con anotaciones, la entidad aceptaría estados inválidos por otros caminos, y `[ApiController]` respondería con su propio formato. Con DTOs nullables, un campo faltante llega como `null` al setter y lo rechaza el dominio, así que todo mensaje de validación sale de un solo lugar. El DTO solo rechaza lo que el dominio no puede distinguir, como un id ausente. El mapeo vive en `Models`, que depende de `Domain` y nunca al revés: el servicio trabaja con entidades y no cambia si cambia el JSON.

**Conceptos del curso.** Information Expert, encapsulamiento e invariantes, TDD con triangulación, DRY, YAGNI.

**Evidencia.** PR #4; `Skill` y sus 30 tests, con el historial rojo/verde/refactor; 100 % de líneas y ramas en `Domain`. Los tests de valores límite se validaron con una mutación de las guardas (`<` por `<=`) que los tests anteriores no detectaban. Diagramas de secuencia del catálogo de skills.

**Uso de IA.** Claude Code propuso los setters que validan, los DTOs nullables y el mapeo en `Models`. El plan tenía dos requests para alta y modificación, y durante la implementación Claude propuso unificarlos porque reciben los mismos atributos. Las validaciones de `User` se definieron con Codex. Se descartaron las anotaciones y AutoMapper, que sería una dependencia nueva para conversiones triviales.

---

## 8. Alcance por rol y propiedad de los recursos

**Problema.** Los filtros conocen el rol, pero no el recurso. Solo el organizador de un torneo define sus skills obligatorias y falla sus batallas, el jugador cancela solo su inscripción, y las consultas muestran a cada rol algo distinto.

**Alternativas.** (a) Un filtro que cargue el recurso y verifique la propiedad. (b) Que el servicio reciba al usuario autenticado y valide sobre el recurso cargado. En las consultas: 403 o filtrar lo que no le corresponde al rol. En el detalle de un recurso ajeno: 403 o 404.

**Decisión y justificación.** (b). Un filtro que cargue el torneo duplicaría la búsqueda y llevaría una regla de negocio a la WebApi. Los filtros cortan por rol, y la propiedad la valida `Tournament.EnsureOrganizedBy`, que lanza una subclase de `ForbiddenException` (403). Los listados filtran según el rol: el Jugador ve lo suyo (en batallas, las de los torneos en los que participa), el Organizador lo de sus torneos y el Administrador todo. Pedir por id una batalla de otro torneo es 403 y no 404, porque los ids son globales y no hay nada que ocultar. La excepción es el anónimo que pide un torneo Cancelado: recibe el mismo 404 que con un id inexistente, para no revelar que existe.

**Conceptos del curso.** Mínimo privilegio, autorización por rol frente a autorización sobre el recurso, frontera 403/404/409.

**Evidencia.** `TournamentService`, `BattleService` y `RegistrationService`; tests de alcance por rol en `BattleServiceTests` y `RegistrationQueryIntegrationTests`; carpeta `battles/05` de Postman, que prueba el alcance de cada rol.

**Uso de IA.** Claude Code propuso validar la propiedad en el servicio, filtrar el listado y responder 403 en el detalle ajeno. También propuso que la lectura del catálogo fuera pública; diferir su autorización hasta tener los filtros fue decisión del equipo. OpenCode propuso la estructura de la consulta de inscripciones. La revisión de 2.5 eliminó una sobrecarga de `SetStatus` que no recibía al usuario, para que ninguna transición de estado se saltara el chequeo de rol.

---

## 9. Reglas de ELO: la regla es un dato y la fórmula, una Strategy (D1)

**Problema.** El Obligatorio 2 pide que el Administrador cree y modifique reglas de ELO con un factor K y que cada torneo use la suya. En el Obligatorio 1, K = 32 estaba fijo dentro de `StandardEloCalculator`, la única implementación de `IEloCalculator`.

**Alternativas.** (a) Un dato, `EloRule` con nombre y K, que el calculador recibe. (b) Una implementación de `IEloCalculator` por regla, registrada en DI. (c) Las dos: reglas con nombre que eligen una estrategia y le pasan K.

**Decisión y justificación.** (a). Las reglas se crean con la aplicación corriendo, y desde la UI solo se puede crear un dato, no una clase. Lo que cambia entre reglas, según la letra, es K y no la fórmula. `IEloCalculator` sigue siendo el punto de extensión de la fórmula: una fórmula nueva es una clase más su registro en DI, y `Battle.Resolve` no cambia. El torneo referencia la regla, y al fallar se usa el K vigente. (c) agregaba un catálogo de estrategias que nadie pidió. No hay baja, porque una regla en uso dejaría torneos sin cálculo.

**Conceptos del curso.** OCP y Strategy frente a configuración por datos, invariantes en la entidad, frontera 400/409.

**Evidencia.** PR #47 (`EloRuleTests`, `EloRuleServiceTests`, `EloRulesControllerTests`, `EloRuleIntegrationTests`), PR #54 (K de la regla del torneo al fallar), migraciones `AddEloRules` y `AddTournamentEloRule`.

**Uso de IA.** La decisión es del plan del Obligatorio 2 (Manuel). Claude Code implementó el ticket y propuso exigir `kFactor` en el DTO: como 0 es un K válido, un `POST` sin el campo creaba en silencio una regla con K = 0. Codex señaló en la review automática que dos altas simultáneas con el mismo nombre daban 500, y se tradujo el índice único a 409. Ciapessoni aprobó el PR sin pedir cambios.

---

## 10. Importadores de skills: contrato aislado y carga desde bytes (D4, D5)

**Problema.** Un tercero escribe importadores sin referenciar la solución, y se cargan por reflection desde `Plugins/` sin recompilar ni reiniciar. Había que decidir qué ve el tercero y cómo se cargan las dll. La trampa: si el contrato se carga dos veces, el `ISkillImporter` del plugin es otro tipo y el menú queda vacío sin ningún error.

**Alternativas.** Contrato: (a) un assembly de abstracciones con DTOs propios o (b) que el plugin referencie `Domain` y devuelva `Skill`. Carga: (a) `Assembly.LoadFrom`, (b) los bytes con `Assembly.Load(byte[])` o (c) un `AssemblyLoadContext` por plugin.

**Decisión y justificación.** `SkillImporters.Abstractions`, sin referencias a la solución, con `ImportedSkill` todo como texto: el importador solo traduce el archivo, y las reglas de 2.2 quedan en un único lugar, el alta de `SkillService`. Con (b), un cambio en `Skill` rompería los plugins de terceros. La carga lee los bytes en cada pedido: no bloquea el archivo, una dll nueva aparece sin reiniciar y el contexto anónimo resuelve el contrato en el de la aplicación, así se carga una sola vez. Se cachea por ruta y fecha, y un plugin roto se ignora sin ocultar a los demás. `ISkillImporterProvider` esconde la reflection, así que `SkillImportService` se prueba con un proveedor simulado.

**Conceptos del curso.** DIP, OCP, independencia de librerías, reflection e identidad de tipos.

**Evidencia.** PR #49 (`PluginSkillImporterProviderTests`, con plugins compilados con Roslyn durante el test), importadores JSON y XML en su propio assembly (PR #61) y `docs/extensibilidad.md`.

**Uso de IA.** D4 y D5 son del plan (Manuel). Claude Code propuso cargar desde bytes y no con un contexto propio, saltear la copia del contrato y el caché por fecha. Codex señaló en la review automática las dependencias propias de un plugin, los tipos que no cargan, los constructores que fallan y los genéricos abiertos; se aceptaron los cuatro.

---

## 11. Auditoría: logger explícito en una transacción compartida (D3)

**Problema.** Las altas, modificaciones y cambios de estado de skills y torneos se auditan con fecha, entidad, descripción y responsable. Los repositorios guardan enseguida, así que si la auditoría falla después de confirmar el cambio, el cambio queda sin registro.

**Alternativas.** (a) Decorators sobre los servicios. (b) Un interceptor de `SaveChanges` en EF. (c) Llamadas explícitas a `IAuditLogger` dentro de una transacción compartida.

**Decisión y justificación.** (c). El caso de uso es quien conoce al responsable, el cambio y el importador; un decorator tendría que recibir esos datos y envolver un guardado previo, y un interceptor tendría que interpretar el grafo seguido para distinguir cambios de negocio. `ITransactionRunner.Execute` abre la transacción en el mismo contexto, y el servicio guarda y registra adentro: si falla el registro se deshace el cambio (foro, 11/11). `AuditLogger` exige una transacción activa y un responsable humano. Las descripciones las arman `AuditDescription` y `TournamentAuditDescription`.

**Conceptos del curso.** SRP, atomicidad, Pure Fabrication, inversión de dependencias (`ITransactionRunner` vive en `IDataAccess`).

**Evidencia.** PR #53 (OD2-112) y PR #57 (OD2-113); `TransactionFailurePreservationTests` y las pruebas SQLite con un trigger que hace fallar el INSERT de auditoría; diagramas `clases-auditoria` y `secuencia-auditoria-torneo`.

**Uso de IA.** Manuel delegó la elección técnica de D3, y la implementó Ciapessoni con Codex. La review del PR #53 exigió responsable humano en todo registro, y se retiró el registro "de sistema" que no tenía consumidores.

---

## 12. Concurrencia optimista: token del agregado, guardado único e índice filtrado (D6)

**Problema.** Dos requests simultáneos podían superar el cupo de un torneo, fallar dos veces una batalla o pisar el ELO de un jugador: cada uno leía, validaba y guardaba sin enterarse del otro (error F1 del Obligatorio 1).

**Alternativas.** `rowversion` de SQL Server con emulación en SQLite, un `Guid` gestionado por la aplicación o bloqueo pesimista.

**Decisión y justificación.** Un `ConcurrencyToken` `Guid` en `Tournament` y `User`, que `TournamentRepository.Update` renueva en cada guardado; funciona igual en SQL Server y en el SQLite de los tests, y no bloquea. El fallo de una batalla guarda jugadores y torneo en un único `SaveChanges`, así un conflicto no deja efectos a medias. Un índice único filtrado impide dos inscripciones Aceptadas del mismo jugador aunque un guardado omita el token. Los conflictos se traducen en `DataAccess` a 409 de la jerarquía (`ConcurrentModification` y `PlayerAlreadyRegistered`), sin reintentos que decidan sobre datos viejos.

**Conceptos del curso.** Optimistic Offline Lock, atomicidad del agregado, integridad declarativa, frontera 409.

**Evidencia.** PR #51 (OD2-96), con tests de dos contextos sobre la misma base SQLite; migraciones `AddTournamentConcurrencyToken`, `AddAcceptedRegistrationUniqueIndex` y `AddUserConcurrencyToken`.

**Uso de IA.** Codex hizo el diagnóstico y propuso el `Guid` portable y el índice filtrado; Ciapessoni autorizó el alcance y Manuel lo aceptó en la review. En el historial se documentó qué tests no tuvieron rojo propio en lugar de reescribirlo.

---

## 13. Base del front Angular: ubicación, librería de UI y token (D7, D8, D10)

**Problema.** Tres integrantes construyen pantallas en paralelo. Antes de la primera había que fijar dónde vive el front, qué librería de UI usa, dónde se guarda el token y cómo se manejan los errores, para que cada pantalla repita la misma receta.

**Alternativas.** `frontend/` en la raíz o dentro de `src/`; Bootstrap, Angular Material o Nebular; `localStorage`, `sessionStorage` o cookie; errores por pantalla o en un único interceptor.

**Decisión y justificación.** `frontend/` fuera de la `.slnx`, para que `dotnet format` y el CI de la cátedra no lo recorran. Bootstrap 5.3 solo CSS: no hay una API extra que aprender y da un aspecto consistente; Material se descartó porque las pantallas de la letra no necesitan sus componentes con lógica. `sessionStorage`, porque el token no vence en la API y en `localStorage` quedaría vivo; la cookie, porque la API lee el header. Un interceptor muestra `message` y `details` de cualquier rechazo y otro agrega el token solo a la URL de la API. `core/`, `shared/` y `features/` con rutas lazy y `roleGuard`.

**Conceptos del curso.** SPA, rutas lazy, interceptores y guards, heurísticas de Nielsen.

**Evidencia.** PR #46 (OD2-117) y `frontend/README.md`.

**Uso de IA.** Claude Code propuso Bootstrap solo CSS, el manejo global de errores y limitar el token a la URL de la API; Manuel eligió las versiones. Codex señaló en la review automática que el logout borraba el token aunque la revocación fallara; se aceptó.

---

## 14. Cuadro gráfico del torneo: columnas por ronda y campeón derivado

**Problema.** El cuadro eliminatorio muestra a los jugadores de cada batalla, resalta ganadores y campeón y deja vacías las rondas que faltan. Pero `EloPairingStrategy` reempareja cada ronda, así que los ganadores de dos batallas vecinas no tienen por qué cruzarse.

**Alternativas.** Un árbol con líneas o una columna por ronda sin líneas. Para el campeón: agregarlo al detalle en el backend o derivarlo en el front.

**Decisión y justificación.** Columnas sin líneas, porque las líneas sugerirían cruces que no existen. El campeón es la única inscripción Aceptada de un torneo Finalizado, la misma regla de `Tournament.Finish`, así que se deriva en el front sin cambiar el contrato. El cuadro es un componente presentacional que recibe el detalle con `input()`.

**Conceptos del curso.** Componentes contenedor y presentacional, reutilización, reglas en el dominio.

**Evidencia.** PR #86 (OD2-129), probado con cupos de 4, 8 y 64 y con cada rol.

**Uso de IA.** Claude Code propuso no dibujar líneas y derivar el campeón, y escribió el componente; se descartaron el árbol con líneas y el cambio en el backend.

---

## 15. Torneo Suspendido: el mismo `PATCH` de estado, motivo en el torneo y guard en el dominio (D9)

**Problema.** El Obligatorio 2 agrega el estado Suspendido: el Organizador suspende su torneo indicando el motivo y después lo reanuda, y el Administrador puede cancelarlo también mientras está suspendido. Mientras dura la suspensión no se puede lanzar skills ni fallar batallas. Había que decidir cómo se expresan las transiciones en la API, quién autoriza cada una, dónde vive el motivo y dónde se bloquean esas operaciones.

**Alternativas.** Transiciones: (a) endpoints de acción (`POST /tournaments/{id}/suspend` y `/resume`) o (b) el mismo `PATCH` de estado que ya usan cancelar y finalizar. Autorización: un atributo por endpoint o según el estado destino, en el servicio (D9). Motivo: solo en la auditoría o como dato del torneo. En el servicio: un método por transición o un parámetro `reason` opcional en `SetStatus`. Bloqueos: un guard por endpoint en el controller o un guard en el dominio, y reutilizar `TournamentNotInProgress` o una excepción propia.

**Decisión y justificación.** (b): `PATCH /tournaments/{id}` con `{ "status": "Suspended", "reason": "…" }` suspende y con `{ "status": "InProgress" }` reanuda. Mantiene un único punto de entrada para el ciclo de vida del torneo, sin verbos en la URI. Como el endpoint es el mismo para todas las transiciones, un atributo no alcanza: `TournamentService.SetStatus` autoriza según el estado destino (cancelar es del Administrador, también desde Suspendido; finalizar, suspender y reanudar, del Organizador dueño). El motivo es un dato del torneo (`SuspensionReason`, recortado y de 10 a 200 caracteres, como pide el foro del 15/10): lo valida `Tournament.Suspend(reason)`, y `Resume()` y `Cancel()` lo borran, porque la historia queda en la auditoría. El parámetro opcional deja intactos a los llamadores de cancelar y finalizar; con un método por transición, el controller tendría que elegir el método según el body. Para los bloqueos, `Tournament.EnsureIsNotSuspended` lanza `TournamentSuspendedException` (409, con el motivo), y `BattleService` lo invoca al lanzar y al fallar después de validar participación, turno y autorización, para no cambiar los códigos ya documentados. Con una excepción propia, el cliente distingue la suspensión de una batalla que no está Pendiente. Generar rondas, finalizar y modificar ya quedaban bloqueados, porque exigen En curso o Abierto.

**Conceptos del curso.** Transiciones y guardas de estado en la entidad (Information Expert), autorización en el servicio según el caso de uso, contrato REST uniforme, frontera 400/409, una excepción por motivo.

**Evidencia.** PR #76 (OD2-109): 13 ciclos rojo/verde, `TournamentSuspensionTests`, `TournamentSuspensionServiceTests`, migración `AddTournamentSuspensionReason` y diagrama de estados del torneo. PR #85 (OD2-110): `BattleServiceTests` y `BattleSuspensionIntegrationTests`, y los diagramas de secuencia de lanzar y fallar actualizados. PR #82 (OD2-111): pantallas de suspender y reanudar.

**Uso de IA.** D9 es del plan del Obligatorio 2 (Manuel). Claude Code propuso el parámetro opcional y borrar el motivo al salir de Suspendido, y escribió los ciclos TDD de OD2-109; se descartaron los endpoints de acción y la autorización por atributo. Codex señaló en la review del PR #76 que un `status` numérico fuera del enum finalizaba el torneo; se aceptó, con su test rojo. En OD2-110, a pedido de Rodríguez, Codex y OpenCode (modelo Big Pickle) propusieron el guard en `Tournament` y la excepción propia, y Claude Code cerró el PR; se descartaron el guard en controllers y reutilizar `TournamentNotInProgress`.
