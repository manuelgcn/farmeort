# Bitácora de decisiones de diseño (resumen para la entrega)

Este resumen reúne las ocho decisiones con más impacto en la estructura, la mantenibilidad, la extensibilidad y la testeabilidad de FarmeORT. Sale de las 32 entradas de `bitacora-de-diseno.md`, que conserva el registro completo con fechas y evidencia detallada. Cada entrada indica qué propuso una herramienta de IA y qué se aceptó, se rechazó o se modificó.

---

## 1. Capas en assemblies e inversión de dependencias

**Problema.** La letra exige independencia de librerías: cada paquete lógico en su propio assembly y las implementaciones detrás de interfaces.

**Alternativas.** (a) Un único proyecto WebApi con carpetas por capa, separadas solo por namespace. (b) Un assembly por paquete lógico, con la dirección de dependencias fija.

**Decisión y justificación.** (b), con ocho assemblies: `WebApi`, `Domain`, `IBusinessLogic`, `BusinessLogic`, `IDataAccess`, `DataAccess`, `Models` y `Exceptions`. Los controllers solo conocen las interfaces de `IBusinessLogic`. `WebApi` referencia las implementaciones únicamente para registrarlas en `Program.cs`, y nadie referencia a `WebApi`. Con carpetas, nada impide que un controller use un repositorio concreto: la regla dependería de la disciplina del equipo y no del compilador. Como cada capa depende de interfaces, se prueba con Moq sin levantar la base, y pasar de repositorios en memoria a EF Core solo tocó `Program.cs`.

**Conceptos del curso.** Inversión de dependencias (DIP), inyección por interfaz, independencia de librerías.

**Evidencia.** PR #1; diagramas de paquetes y de componentes; `InMemoryApiFactory`, que en los tests de integración cambia los repositorios EF por los en memoria sin tocar otra clase.

**Uso de IA.** Claude Code propuso esta división y armó el esqueleto. El equipo lo aceptó sin cambios.

---

## 2. El agregado `Tournament` y las reglas en el dominio

**Problema.** Las reglas centrales de la letra relacionan un torneo con todas sus partes: cupo e inscripción repetida (1.5), rondas (2.5), turnos y skills obligatorias (1.8), fallo (1.9) y cascada de la cancelación (2.3). Había que decidir dónde viven y cómo se persisten.

**Alternativas.** (a) Reglas en los servicios, con un repositorio por entidad; un primer intento de 1.5 agregaba un `IRegistrationRepository`. (b) `Tournament` como raíz de un agregado con inscripciones, rondas y batallas, las reglas en las entidades y un único repositorio.

**Decisión y justificación.** (b). `Tournament.Register`, `AddRound`, `Finish` y `Cancel`, y `Battle.Cast` y `Resolve`, validan todo antes de modificar: un rechazo no deja el agregado a medias, y cada regla se prueba sin mocks. El servicio busca el torneo, le pasa lo que la entidad no conoce (el repertorio del jugador, el cálculo de ELO) y lo guarda. Con un repositorio por entidad, lo mismo se guardaría por dos caminos que pueden desincronizarse. `Battle.Cancel()` es `internal` porque, según la letra, solo la cancelación del torneo cancela una batalla.

**Conceptos del curso.** Agregados y consistencia, modelo rico frente a anémico, Information Expert (GRASP), encapsulamiento.

**Evidencia.** Modelo de dominio; diagramas de secuencia de inscripción, rondas, lanzar skill y fallar batalla, con cada regla como fragmento `break`; `TournamentRegistrationTests`, `TournamentRoundTests`, `BattleCastTests` y `BattleVerdictTests`.

**Uso de IA.** Claude Code generó el modelo inicial, y el equipo propuso `Registration` como clase de asociación. En 1.5, Claude propuso descartar el repositorio paralelo y llevar las reglas al agregado. Luego, decidir que reinscribirse crea una inscripción nueva obligó a modificar el modelo: `Registration` dejó de ser clase de asociación, que admite una sola instancia por par jugador–torneo. Antes de la entrega, Claude contrastó el código con la letra y detectó que cancelar un torneo no cancelaba sus batallas; la corrección quedó en el agregado.

---

## 3. Puntos de extensión: ELO, emparejamiento y estadísticas

**Problema.** 1.10 exige que una regla de ELO nueva no modifique el código que finaliza la batalla, y 2.5 pide un emparejamiento determinístico. El fallo vive en `Battle`, pero `Domain` no puede referenciar `IEloCalculator`, que está en `IBusinessLogic`.

**Alternativas.** Para el ELO: (a) que `Domain` dependa de `IEloCalculator`, invirtiendo la dirección de dependencias; (b) que el servicio calcule los ELO nuevos; (c) que `Battle.Resolve` reciba la función de cálculo. Para el emparejamiento: resolverlo en `RoundService` o detrás de una interfaz. Para las ganadas y perdidas del ranking: contadores en `User` o derivarlas de las batallas.

**Decisión y justificación.** (c). `BattleService` recibe `IEloCalculator` inyectado y le pasa `Calculate` a `Resolve`. Con (b), el servicio tendría que averiguar quién perdió antes de que la batalla valide al ganador, duplicando esa regla. El emparejamiento es una Strategy (`EloPairingStrategy` ordena por ELO, desempata por id y enfrenta al primero con el último). `BattleFactory` elige quién empieza, con el azar del empate aislado en `IRandomChoice` para poder testearlo. Las ganadas y perdidas se derivan de las batallas Finalizadas, porque los contadores duplicarían datos. En todos los casos, una regla nueva es una clase nueva registrada en `Program.cs`.

**Conceptos del curso.** Strategy, Factory, principio abierto/cerrado (OCP), DIP, datos derivados frente a redundantes.

**Evidencia.** Diagrama de clases de los puntos de extensión; `BattleServiceTests`, que verifica con `IEloCalculator` mockeado que el cálculo recibe los ELO previos; tests de emparejamiento con 4 y 8 jugadores.

**Uso de IA.** Claude Code propuso pasar el cálculo como función y derivar las ganadas y perdidas, y Manuel aceptó esto último en lugar de agregar contadores. Ciapessoni diseñó el emparejamiento y la fábrica con ChatGPT/Codex; la revisión eliminó un camino duplicado de finalización. Claude propuso calcular las estadísticas del ranking en una sola pasada y detectó que `EloBefore` se guardaba al crear la batalla, así que la diferencia de ELO podía sumar otro fallo intermedio. Ahora se toma al fallar.

---

## 4. Excepciones de dominio y un único filtro global

**Problema.** Los controllers no pueden tener `try/catch`, pero cada regla rechazada tiene que llegar al cliente con su código HTTP y su motivo, siempre con el mismo cuerpo de error.

**Alternativas.** (a) Cada controller captura y arma la respuesta. (b) Cinco excepciones base, una por código, y un `IExceptionFilter` global que las traduce. Sobre (b): pasar el código `error` como texto o derivarlo del nombre de la clase.

**Decisión y justificación.** (b), con el código derivado del nombre de la clase. Las bases son `ValidationException` (400), `UnauthorizedException` (401), `ForbiddenException` (403), `NotFoundException` (404) y `BusinessRuleException` (409). El filtro hace pattern matching por tipo, que también reconoce las subclases. Así, una regla nueva es una clase de tres líneas (`TournamentNotOpenException : BusinessRuleException`) que sale como 409 con `error = "TournamentNotOpen"`, sin tocar el filtro ni arriesgar errores de tipeo. El 500 nunca devuelve el mensaje ni la traza. Los errores de binding y de JSON usan el mismo cuerpo `{ status, error, message, details }`. Un request mal formado es 400; uno bien formado que choca con el estado del sistema es 409.

**Conceptos del curso.** OCP, polimorfismo, separación de responsabilidades, contrato de API consistente.

**Evidencia.** PR #2; `ExceptionFilter` y sus 6 tests, uno por código más el 500 sin filtrar el mensaje original; `InvalidModelStateResponse`; diagrama de clases de WebApi.

**Uso de IA.** Claude Code detectó que el plan interno usaba un cuerpo simplificado (`{ message }`) que contradecía la especificación, y propuso derivar el código del nombre de la clase. El equipo eligió el contrato completo. Claude también detectó que tres casos de Postman (tipo erróneo, body vacío, JSON inválido) rompían el contrato por la respuesta automática de `[ApiController]`. Limitación conocida: una ruta con un id de tipo inválido o un verbo no soportado responden con el cuerpo vacío.

---

## 5. Autenticación, autorización por rol y contraseñas

**Problema.** 1.1 pide un logout que invalide la sesión, y casi todo depende del rol. Había que elegir el token, dónde autorizar y cómo guardar las contraseñas, que al principio estaban en texto plano.

**Alternativas.** (a) JWT firmado, validado sin estado. (b) Token opaco guardado en el servidor. Para autorizar: chequear el rol en cada acción o usar filtros por atributo. Para las contraseñas: texto plano, un hash de propósito general o el `PasswordHasher` de ASP.NET Core Identity detrás de una interfaz propia.

**Decisión y justificación.** (b): un JWT no se puede invalidar antes de que venza sin una lista de revocados. El token opaco son 32 bytes aleatorios: el logout borra la sesión y el token deja de servir. Hay dos filtros creados con `TypeFilterAttribute`. `AuthenticationFilter` responde 401 si no hay sesión. `AuthorizationFilter(Role)` responde 403 si el rol no coincide y 401 si no encuentra usuario, para fallar cerrado. Un email inexistente y una contraseña incorrecta dan el mismo 401, para no revelar qué emails existen. Las contraseñas pasan por `IPasswordHasher`; `IdentityPasswordHasher` adapta Identity (sal y formato versionado) sin acoplar el dominio a ella, y `User` guarda solo el hash.

**Conceptos del curso.** Aspectos transversales en filtros, mínimo privilegio, fallar cerrado, Adapter, DIP.

**Evidencia.** PR #7; diagrama de clases de WebApi; `AuthenticationFilterTests`, `AuthorizationFilterTests` y `SessionIntegrationTests`; migración `StorePasswordHash`, verificada contra SQL Server sin contraseñas en texto plano.

**Uso de IA.** Las sesiones se implementaron con ChatGPT/Codex. En la revisión, Claude Code señaló que faltaba proteger las escrituras de skills, que sin un administrador inicial quedaban inaccesibles, que un campo faltante debía ser 400 y no 401, y que no había que rechazar `Bearer` de forma especial. Todo se incorporó antes del merge. El hash se diseñó con ChatGPT/Codex. Se rechazaron el texto plano, el hash general y mantener compatibilidad con las contraseñas viejas.

---

## 6. Acceso a datos: repositorios por raíz y el agregado persistido entero

**Problema.** Había que definir el acceso a datos antes de tener EF Core, con filtros que después debían traducirse a SQL, y luego mapear el dominio sin llenarlo de detalles de la base.

**Alternativas.** (a) Un `IRepository<T>` genérico o interfaces específicas. (b) Filtros como `Func` o como `Expression`. (c) Un repositorio por entidad, como pedía el ticket de batallas, o uno por raíz de agregado. (d) Ids y setters públicos en el dominio, o constructores privados y propiedades sombra.

**Decisión y justificación.** Interfaces específicas: `ExistsByCode(code, excludeSkillId)` deja escrita en el contrato una regla que un genérico escondería en un predicado suelto. `Expression`, porque EF Core la traduce a SQL sin cambiar la firma, y en los tests con Moq el predicado capturado se aplica a una lista. Un repositorio por raíz: `TournamentRepository` carga el torneo con inscripciones, rondas, batallas y turnos, y lo guarda en un solo `SaveChanges`. Así, un fallo queda en una transacción junto con el cambio de ELO y la eliminación del perdedor. Code First con migraciones, enums como texto e ids identity. La interfaz pública del dominio no cambió, y el turno actual se deriva de los turnos lanzados en lugar de guardarse como referencia circular.

**Conceptos del curso.** Repository, ISP, DIP, ORM Code First, Fluent API, un repositorio por raíz de agregado.

**Evidencia.** Diagrama de la base de datos y diagrama de clases de DataAccess; migraciones; `TournamentRepositoryTests` y tests de traducción de consultas; colección completa de Postman contra SQL Server Express (477 requests, 1061 aserciones).

**Uso de IA.** Claude Code propuso las interfaces con `Expression` y las convenciones de EF. Detectó que el ticket del repositorio de batallas contradecía el agregado y propuso unirlo con el de torneos; Manuel lo aceptó. Para el filtro por nombre, el plan era confiar en la collation de SQL Server, pero contra la base la versión con `OrdinalIgnoreCase` daba 500. Claude propuso `ToUpper()` de los dos lados, que da el mismo resultado en SQL Server, en Sqlite y en memoria.

---

## 7. Validación en las entidades, DTOs nullables y mapeo en `Models`

**Problema.** Había que decidir dónde viven las reglas de cada atributo (por ejemplo, el código de skill de 5 a 20 caracteres alfanuméricos), de dónde sale el mensaje que ve el cliente y dónde se convierte el JSON en entidad.

**Alternativas.** Para validar: (a) data annotations en los DTOs; (b) validación en el servicio; (c) setters de la entidad que validan, con DTOs de propiedades nullables. Para el mapeo: el controller, el servicio, AutoMapper o métodos `ToEntity()`/`FromEntity()` en los records de `Models`.

**Decisión y justificación.** (c). Las reglas son del dominio: con anotaciones, la entidad aceptaría estados inválidos por otros caminos, y `[ApiController]` respondería con su propio formato. Con DTOs nullables, un campo faltante llega como `null` al setter y lo rechaza el dominio, así que todo mensaje de validación sale de un solo lugar. El DTO solo rechaza lo que el dominio no puede distinguir, como un id ausente. El mapeo vive en `Models`, que depende de `Domain` y nunca al revés: el servicio trabaja con entidades y no cambia si cambia el JSON.

**Conceptos del curso.** Information Expert, encapsulamiento e invariantes, TDD con triangulación, DRY, YAGNI.

**Evidencia.** PR #4; `Skill` y sus 30 tests, con el historial rojo/verde/refactor; 100 % de líneas y ramas en `Domain`. Los tests de valores límite se validaron con una mutación de las guardas (`<` por `<=`) que los tests anteriores no detectaban. Diagramas de secuencia del catálogo de skills.

**Uso de IA.** Claude Code propuso los setters que validan, los DTOs nullables y el mapeo en `Models`. El plan tenía dos requests para alta y modificación, y durante la implementación Claude propuso unificarlos porque reciben los mismos atributos. Las validaciones de `User` se definieron con ChatGPT/Codex. Se descartaron las anotaciones y AutoMapper, que sería una dependencia nueva para conversiones triviales.

---

## 8. Alcance por rol y propiedad de los recursos

**Problema.** Los filtros conocen el rol, pero no el recurso. Solo el organizador de un torneo define sus skills obligatorias y falla sus batallas, el jugador cancela solo su inscripción, y las consultas muestran a cada rol algo distinto.

**Alternativas.** (a) Un filtro que cargue el recurso y verifique la propiedad. (b) Que el servicio reciba al usuario autenticado y valide sobre el recurso cargado. En las consultas: 403 o filtrar lo que no le corresponde al rol. En el detalle de un recurso ajeno: 403 o 404.

**Decisión y justificación.** (b). Un filtro que cargue el torneo duplicaría la búsqueda y llevaría una regla de negocio a la WebApi. Los filtros cortan por rol, y la propiedad la valida `Tournament.EnsureOrganizedBy`, que lanza una subclase de `ForbiddenException` (403). Los listados filtran según el rol: el Jugador ve lo suyo, el Organizador lo de sus torneos y el Administrador todo. Pedir por id una batalla ajena es 403 y no 404, porque los ids son globales y no hay nada que ocultar. La excepción es el anónimo que pide un torneo Cancelado: recibe el mismo 404 que con un id inexistente, para no revelar que existe.

**Conceptos del curso.** Mínimo privilegio, autorización por rol frente a autorización sobre el recurso, frontera 403/404/409.

**Evidencia.** `TournamentService`, `BattleService` y `RegistrationService`; tests de alcance por rol en `BattleServiceTests` y `RegistrationQueryIntegrationTests`; carpeta `battles/05` de Postman, que prueba el alcance de cada rol.

**Uso de IA.** Claude Code propuso validar la propiedad en el servicio, filtrar el listado y responder 403 en el detalle ajeno. También propuso que la lectura del catálogo fuera pública; diferir su autorización hasta tener los filtros fue decisión del equipo. OpenCode propuso la estructura de la consulta de inscripciones. La revisión de 2.5 eliminó una sobrecarga de `SetStatus` que no recibía al usuario, para que ninguna transición de estado se saltara el chequeo de rol.
