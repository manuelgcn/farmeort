<!--
Fuente del PDF del Ob2 (OD2-131). El Word se genera con documentacion-fuera-del-repo/pdf-ob2/generar.py
sobre la plantilla del Ob1 (formato del Documento 302) y Word exporta el PDF con exportar.ps1.
Sintaxis admitida: ver el encabezado de generar.py. Las figuras se citan con @fig-id y las tablas con @tab-id.
-->

# Abstract

FarmeORT: Batallas de Aura es un sistema para organizar torneos de eliminación directa en los que los jugadores se enfrentan lanzando skills por turnos. Está formado por una Web API REST en ASP.NET Core 10, con Entity Framework Core 10 sobre SQL Server Express, y por una aplicación de una sola página en Angular 22 que la consume. El Administrador mantiene los usuarios, el catálogo de skills, las reglas de ELO y los torneos. El Organizador define las skills obligatorias, genera las rondas, falla las batallas y suspende, reanuda o finaliza sus torneos. El Jugador declara su repertorio, se inscribe, lanza skills y ve en el inicio las batallas en las que le toca jugar. La segunda versión agrega reglas de ELO con factor K, la importación de skills con plugins cargados por reflection, el estado Suspendido, la auditoría de skills y torneos, el cuadro gráfico del torneo y el indicador de turno.

Este documento describe el diseño con el modelo de vistas 4+1 [1]: la vista lógica (once paquetes, sus clases, la jerarquía de herencia y la independencia de librerías), la vista de procesos (diagramas de secuencia y máquina de estados del torneo), la vista de desarrollo (componentes y estructura del front) y la vista física (despliegue y modelo de tablas). La quinta vista, la de escenarios, son las funcionalidades del capítulo 1, que los diagramas de secuencia recorren de punta a punta. Justifica el diseño con principios, patrones y las métricas H, A, I y D obtenidas con NDepend, explica los mecanismos de extensibilidad, el impacto de cada cambio del Obligatorio 2 y las cuatro mejoras principales sobre el diseño del Obligatorio 1, y cierra con las pruebas, el uso de IA generativa y la bitácora de decisiones. El anexo contiene los cambios de la API y el informe de cobertura.

# 1. Descripción general y vista de escenarios

## 1.1. Qué hace la solución

FarmeORT es una Web API REST, bajo /api/v1, y una SPA Angular que la usa como único acceso a los datos. El Administrador mantiene usuarios, skills, reglas de ELO y torneos, a los que asigna organizador y regla, y es quien cancela un torneo. El Organizador define hasta dos skills obligatorias, genera las rondas emparejando por ELO, falla las batallas (el ELO de ambos cambia según el K de la regla del torneo y el perdedor queda eliminado), suspende, reanuda y finaliza. El Jugador se registra, declara su repertorio, se inscribe, lanza skills y consulta sus inscripciones. El anónimo consulta torneos, su cuadro, el catálogo y el ranking. El Obligatorio 2 agrega:

- reglas de ELO con nombre y factor K, una por torneo;
- importación de skills con importadores de terceros: una dll copiada a Plugins/ aparece en el menú sin recompilar ni reiniciar (se entregan JSON y XML);
- el estado Suspendido, con motivo, que bloquea lanzar y fallar;
- la auditoría de altas, modificaciones y cambios de estado de skills y torneos;
- el cuadro gráfico del torneo y el indicador de turno del Jugador;
- la corrección con TDD de los cinco errores conocidos del Obligatorio 1 (F1 a F5).

Usa .NET 10, SQL Server Express 2025, MSTest con Moq y Angular 22 con Bootstrap 5.3. Cada pull request ejecuta build, tests con cobertura y formato en GitHub Actions sobre runners self-hosted.

## 1.2. Errores conocidos y funcionalidades no implementadas

Todas las funcionalidades de las dos letras están implementadas. Limitaciones conocidas:

- La protección de concurrencia de un torneo depende de que toda escritura pase por TournamentRepository.Update, que renueva su token de versión.
- Al reemplazar o quitar un importador, el menú se actualiza sin reiniciar, pero el assembly anterior queda en memoria hasta reiniciar la API, porque lo cargado desde bytes no se descarga (aceptado en el foro el 28/10).
- Un parámetro de ruta de tipo inválido (GET /skills/abc) o un verbo no soportado responde 404 o 405 sin el cuerpo de error único.
- Las sesiones no vencen (la letra no lo pide); cambiar la contraseña las cierra todas.
- No se impide que un jugador tenga batallas abiertas en dos torneos: la letra no lo define.

## 1.3. Datos de prueba

Datos/ trae FarmeORT-vacia.sql (esquema y regla Estándar) y FarmeORT-datos.sql, generado jugando la historia con el mismo emparejamiento y la misma fórmula de ELO que la API (@tab-seed). El detalle y las contraseñas están en Datos/README.md.

Tabla: Qué demuestra la base con datos {#tab-seed}
<!-- cols: 30,70 -->
| Datos | Qué permite mostrar |
|---|---|
| 1 Administrador, 2 Organizadores, 15 Jugadores | Cada rol y un ranking con ELO entre 1166 y 1261. |
| Reglas Estándar (K = 32), Competitivo (K = 40), Exhibición (K = 0) | Torneos con distinta regla; con K = 0 nadie cambia de ELO pero cuentan victorias y derrotas. |
| 13 skills (2 inactivas, 3 importadas con JSON) | Catálogo con filtros y repertorios que conservan una skill desactivada. |
| 10 torneos en los cinco estados | Cuadro con campeón, motivo de suspensión, final En arbitraje para fallar, batalla a un turno del arbitraje, cupo completo (409) y torneo al que le falta un jugador. |
| Turnos pendientes y 44 registros de auditoría | Indicador de turno (el torneo Suspendido no aparece) e historial de skills y torneos. |

# 2. Vista lógica

Los diagramas van después del texto de cada capítulo, en páginas A3, que el Documento 302 admite para diagramas complejos. Los de clases muestran los parámetros sin sus tipos.

## 2.1. Paquetes y dependencias

La solución tiene once paquetes, cada uno en su assembly y con el nombre de su namespace (@fig-paquetes); no se incluyen los proyectos de test. Las dependencias van hacia el dominio y las abstracciones: WebApi referencia BusinessLogic y DataAccess solo para registrarlos en Program.cs, y nadie referencia a WebApi ni a los importadores, que se cargan por reflection. @fig-paquetes-anidados muestra con el conector de nesting los subpaquetes de Models y WebApi.

Tabla: Responsabilidad de cada paquete {#tab-paquetes}
<!-- cols: 25,45,30 -->
| Paquete | Responsabilidad | Depende de |
|---|---|---|
| FarmeORT.WebApi | 16 controllers sin lógica de negocio, filtros, AdministratorBootstrap y Program.cs (registro de DI). | IBusinessLogic, IDataAccess, Models, Exceptions, Domain; BusinessLogic y DataAccess solo para DI |
| FarmeORT.Models | Records de request y response por recurso, con ToEntity() y FromEntity(). | Domain, IBusinessLogic, Exceptions, SkillImporters.Abstractions |
| FarmeORT.IBusinessLogic | Interfaces de 12 servicios y 8 puntos de extensión; records de entrada y consulta. | Domain, SkillImporters.Abstractions |
| FarmeORT.BusinessLogic | Casos de uso, ELO, emparejamiento, auditoría y carga de plugins. | IBusinessLogic, IDataAccess, Domain, Exceptions, SkillImporters.Abstractions |
| FarmeORT.IDataAccess | Interfaces de 8 repositorios y de ITransactionRunner. | Domain |
| FarmeORT.DataAccess | FarmeORTContext, mapeo, migraciones, repositorios EF y en memoria, TransactionRunner. | IDataAccess, Domain, Exceptions |
| FarmeORT.Domain | Entidades, enums y reglas; no conoce persistencia ni HTTP. | Exceptions |
| FarmeORT.Exceptions | Cinco bases, una por código HTTP, y una subclase por motivo. | – |
| SkillImporters.Abstractions | Contrato de un importador: ISkillImporter, ImporterParameter, ImportedSkill. | – |
| SkillImporters.Json / .Xml | Un importador por formato, copiado a Plugins/ al compilar. | SkillImporters.Abstractions |

**Independencia de librerías.** Casi todos los tipos son public: la interfaz de cada assembly es lo que usan los demás. Se exponen completos los tres de contratos (IBusinessLogic, IDataAccess y SkillImporters.Abstractions), Exceptions, Models y Domain. BusinessLogic y DataAccess son implementación: solo los usa Program.cs al registrar la inyección, y cambiarlos no recompila a sus clientes. A WebApi y a los importadores no los referencia nadie. En Domain, los constructores para EF son privados, Battle.Cancel() es internal y el estado de una batalla solo cambia por sus métodos; Tournament, Skill, User y EloRule tienen setters públicos.

## 2.2. Exceptions y jerarquía de herencia

La única jerarquía de herencia propia es la de las excepciones (@fig-exceptions): una base por código HTTP y una subclase por motivo; del framework solo se heredan ControllerBase, DbContext, TypeFilterAttribute y Exception. El ExceptionFilter traduce por la base, así que el Obligatorio 2 sumó siete motivos, como ConcurrentModification y TournamentSuspended (409), sin agregarle casos.

## 2.3. Domain, IBusinessLogic y BusinessLogic

Tournament es la raíz del agregado con inscripciones, rondas, batallas, participantes y turnos (@fig-dominio); las reglas que los relacionan son métodos de Tournament y Battle. El Obligatorio 2 suma EloRule, que el torneo referencia; Suspended con su motivo y los métodos Suspend y Resume; AuditLog; y un ConcurrencyToken en Tournament y User.

Cada servicio implementa su interfaz y recibe sus dependencias por constructor (@fig-servicios). @fig-extension muestra los puntos de extensión y quién los implementa. Los nuevos son ISkillImporterProvider, que esconde la reflection, e IAuditLogger, que los servicios de skills y torneos invocan dentro de la transacción de ITransactionRunner (@fig-auditoria-torneo).

## 2.4. WebApi, DataAccess, importadores y Models

Los controllers dependen solo de interfaces de servicio (@fig-webapi). Cada repositorio EF implementa la interfaz de su raíz de agregado (@fig-dataaccess). El contrato de los importadores no referencia la solución (@fig-plugins): un importador declara nombre y parámetros y devuelve ImportedSkill con todo como texto, así la validación queda en un solo lugar, el alta de SkillService. En Models (@fig-models), los requests tienen propiedades nullables y ToEntity() pasa los valores al dominio, que los valida.

<!-- a3 landscape -->

![Diagrama de paquetes por capas](diagramas/diagrama-paquetes.png){#fig-paquetes height=9.2}

![Jerarquía de excepciones](diagramas/clases-exceptions.png){#fig-exceptions height=12.3}

<!-- a3 portrait -->

![Paquetes anidados de WebApi y Models](diagramas/diagrama-paquetes-anidados.png){#fig-paquetes-anidados height=9.7}

![Modelo de dominio (paquete FarmeORT.Domain)](diagramas/Modelo de Dominio FarmeORT.png){#fig-dominio height=24.2}

<!-- a3 landscape -->

![Servicios de BusinessLogic y sus interfaces](diagramas/clases-businesslogic-servicios.png){#fig-servicios height=10.8}

![Puntos de extensión: Strategy, Factory y Adapter](diagramas/clases-businesslogic-extension.png){#fig-extension height=10.9}

![Controllers y filtros de WebApi](diagramas/clases-webapi.png){#fig-webapi height=12.1}

![Repositorios de DataAccess y sus interfaces](diagramas/clases-dataaccess.png){#fig-dataaccess height=9.6}

<!-- a3 portrait -->

![Contrato de los importadores y su carga](diagramas/clases-plugins-importadores.png){#fig-plugins}

![Records de request y response de Models](diagramas/clases-models.png){#fig-models}

<!-- a4 -->

# 3. Vista de procesos

Cada secuencia muestra el camino principal de una interacción nueva o de una prioritaria que cambió; los rechazos se listan en su nota, y el diagrama completo, con un break por rechazo, está en docs/diagramas. De las secuencias del Obligatorio 1, inscripción (1.5) y Tournament.AddRound no cambiaron; las de skills (2.2) y rondas (2.5) se rehicieron con el patrón de @fig-auditoria-torneo.

## 3.1. Estados del torneo

Suspended solo se alcanza desde InProgress y Resume vuelve a él (@fig-estados); mientras dura, Tournament.EnsureIsNotSuspended rechaza lanzar y fallar con 409 y el motivo. Toda transición se audita.

## 3.2. Cargar los plugins e importar skills

La carga lee cada dll como bytes, descarta la copia del contrato y cachea por ruta y fecha (@fig-carga-plugins). SkillImportService ejecuta el importador y crea cada skill con el alta de SkillService; la respuesta lista importadas y rechazadas con su motivo (@fig-importar).

## 3.3. Auditoría de un torneo

TournamentService modifica dentro de ITransactionRunner.Execute y llama a IAuditLogger.Record después del guardado y antes de confirmar (@fig-auditoria-torneo). Si falla el registro se deshace el cambio: operación y auditoría son atómicas (foro, 11/11).

## 3.4. Lanzar una skill (1.8) y fallar una batalla (1.9)

BattleService descarta un torneo Suspendido y delega en Battle.Cast, que valida turno, repertorio, repetición y obligatorias pendientes (@fig-lanzar). Si dos lanzamientos compiten, el token del torneo hace fallar al segundo con 409. Al fallar, Battle.Resolve recibe elo.Calculate y el K de la regla del torneo: el dominio decide ganador y perdedor sin depender de IEloCalculator (@fig-fallar). Jugadores y torneo se guardan en un único SaveChanges, así un conflicto no deja efectos a medias.

<!-- a3 portrait -->

![Máquina de estados del torneo](diagramas/estados-torneo.png){#fig-estados}

![Secuencia de la carga de plugins desde Plugins/](diagramas/secuencia-carga-plugins-resumen.png){#fig-carga-plugins height=25.0}

![Secuencia de la importación de skills](diagramas/secuencia-importar-skills-resumen.png){#fig-importar height=17.1}

![Secuencia de la auditoría al modificar un torneo](diagramas/secuencia-auditoria-torneo-resumen.png){#fig-auditoria-torneo height=16.9}

![Secuencia del lanzamiento de una skill](diagramas/secuencia-lanzar-skill-resumen.png){#fig-lanzar height=17.8}

![Secuencia del fallo de una batalla](diagramas/secuencia-fallar-batalla-resumen.png){#fig-fallar height=16.1}

<!-- a4 -->

# 4. Vista de desarrollo y vista física

## 4.1. Componentes y despliegue

Cada assembly es un componente y las flechas son las referencias directas de cada proyecto (@fig-componentes). Los contratos (IBusinessLogic, IDataAccess y SkillImporters.Abstractions) están en componentes propios para que WebApi, BusinessLogic y los plugins dependan de abstracciones: WebApi referencia BusinessLogic y DataAccess solo para registrarlos en Program.cs. Domain y Exceptions no dependen de infraestructura, así sus reglas se prueban sin base ni HTTP. Models aísla el contrato HTTP del dominio. Y cada importador se despliega por separado: un formato nuevo es una dll que nadie referencia y que BusinessLogic carga por reflection.

El servidor tiene IIS con dos sitios (la SPA compilada y la WebApi publicada en Release con Plugins/) y SQL Server Express (@fig-despliegue). El navegador descarga la SPA y le habla a la API por HTTP; la API usa la base por TDS. CORS y la cadena de conexión se configuran en appsettings.json, sin recompilar.

## 4.2. Modelo de datos y mecanismo de acceso

EF Core Code First [8] genera doce tablas en dieciséis migraciones, ocho del Obligatorio 2 (@fig-tablas): EloRules, con la regla Estándar como dato semilla; AuditLogs, con un índice por entidad y fecha; en Tournaments, la FK a la regla, el motivo de suspensión y el token de concurrencia; y en Registrations, un índice único filtrado que impide dos inscripciones Aceptadas del mismo jugador. Los enums van como texto; las FK al padre de un agregado borran en cascada y las demás son Restrict, para no perder historia.

Cada raíz de agregado tiene su interfaz en IDataAccess y su implementación EF, registradas como Scoped: un FarmeORTContext por request. TournamentRepository carga el agregado entero y lo guarda en un único SaveChanges con un token nuevo; si otro request lo cambió antes, FarmeORTContext traduce el conflicto a 409 ConcurrentModification. ITransactionRunner abre una transacción en el mismo contexto cuando una operación se guarda junto con su auditoría.

<!-- a3 portrait -->

![Diagrama de componentes](diagramas/diagrama-componentes.png){#fig-componentes}

![Modelo de tablas de la base de datos](diagramas/modelo-base-de-datos.png){#fig-tablas height=18.2}

![Diagrama de despliegue](diagramas/diagrama-despliegue.png){#fig-despliegue}

![Estructura del front: core, shared, layouts y features](diagramas/estructura-frontend.png){#fig-front height=20.0}

<!-- a4 -->

# 5. Frontend Angular

## 5.1. Estructura

La SPA vive en frontend/, fuera de la solución .NET (@fig-front, con los diagramas del capítulo 4). core/ tiene lo transversal: AuthService, los interceptores de autenticación y de errores, roleGuard y anonymousGuard; shared/, la alerta de error y validaciones; layouts/, el menú por rol; y features/, una carpeta por funcionalidad con componentes, servicio HTTP y modelos. Cada feature es una ruta lazy, con roleGuard si exige rol, así tres personas agregaron pantallas sin pisarse. Hay dos ciclos entre features (tournaments con battles y con registrations) porque el detalle del torneo usa modelos de ambas y el servicio de registrations; moverlos a shared/ los quitaría.

## 5.2. Decisiones de diseño y usabilidad

- **Un servicio por recurso** y la URL de la API solo en environment.ts.
- **Token en sessionStorage (D8):** muere al cerrar la pestaña, y como no vence en la API, en localStorage quedaría vivo. El interceptor lo agrega sin Bearer y solo a la API.
- **Errores en un único lugar:** el interceptor muestra message y details del cuerpo de error en una alerta fija; un 401 fuera del login limpia la sesión y lleva al login.
- **Bootstrap 5.3 solo CSS (D7)** con un tema propio sobre sus variables, que sigue el modo claro u oscuro del sistema: sin una API extra que aprender y con un aspecto consistente.
- **Heurísticas de Nielsen [9]:** estado visible (carga, vacío y error en cada pantalla, color por estado del torneo), consistencia, prevención de errores (confirmación antes de cancelar, suspender o quitar, y botones bloqueados durante una operación), el motivo de cada rechazo tal cual lo da la API, y menú adaptado al celular con foco visible y contraste AA.
- **Importación desde metadatos:** el menú y un control por parámetro salen de GET /skill-importers, así un importador nuevo aparece sin tocar el front.
- **Cuadro gráfico:** una columna por ronda y sin líneas, porque EloPairingStrategy reempareja cada ronda y las líneas sugerirían cruces falsos; el campeón se deriva con la regla de Tournament.Finish. Es un componente presentacional que recibe el detalle con input().
- **Indicador de turno:** un hijo del inicio, solo para el Jugador, que consume GET /players/me/battles (@fig-inicio-jugador). El panel se resalta, cuenta las batallas pendientes y cada fila lleva a su batalla. El menú lateral agrupa las pantallas por tema y deja el rol a la vista; en el celular se pliega en un botón.

![Inicio del Jugador con el indicador de turno (docs/capturas)](capturas/inicio-jugador.png){#fig-inicio-jugador height=10.8}

# 6. Justificación del diseño

## 6.1. Inyección de dependencias y patrones

Program.cs registra cada interfaz con su implementación: Scoped lo que usa el contexto de EF y Singleton lo que no tiene estado, más ISkillImporterProvider, que guarda el caché de plugins. Todo se recibe por constructor y se tipa contra la interfaz: se prueba con Moq, los tests de integración cambian los repositorios EF por los en memoria y una regla nueva no modifica a quien la usa. @tab-patrones resume los patrones con el diagrama que los muestra.

Tabla: Patrones aplicados {#tab-patrones}
<!-- cols: 19,37,44 -->
| Patrón | Dónde (diagrama) | Qué aporta |
|---|---|---|
| Strategy [2] | IEloCalculator, IPairingStrategy (@fig-extension, @fig-fallar) | Una fórmula o un emparejamiento nuevo es una clase registrada en DI; BattleService y RoundService no cambian. |
| Plugin [6] | ISkillImporter, PluginSkillImporterProvider (@fig-plugins, @fig-carga-plugins) | Un formato nuevo es una dll en Plugins/, sin recompilar ni reiniciar. |
| Factory [2] | IBattleFactory con IRandomChoice (@fig-extension) | Concentra la creación de batallas; el azar del empate se reemplaza en los tests. |
| Adapter [2] | IdentityPasswordHasher (@fig-extension) | Servicios y dominio dependen de IPasswordHasher, no de ASP.NET Core Identity. |
| Repository [6] | Un repositorio por raíz (@fig-dataaccess) | Aísla EF Core; las reglas se prueban con repositorios simulados. |
| Optimistic Offline Lock [6] | ConcurrencyToken (@fig-tablas) | Detecta escrituras concurrentes sin bloquear; la segunda recibe 409. |
| Agregado [5] | Tournament y sus partes (@fig-dominio) | Las invariantes que cruzan entidades viven en un lugar y se guardan juntas. |
| DTO [6] | Records de Models (@fig-models) | El contrato HTTP cambia sin tocar servicios ni dominio. |
| Filtros e interceptores [7] | WebApi (@fig-webapi) y core/ del front | Autenticación, autorización y errores se resuelven una vez. |

## 6.2. Principios y manejo de excepciones

De SOLID [3]: responsabilidad única (el controller traduce HTTP, el servicio orquesta, la entidad valida, AuditLogger solo registra); abierto/cerrado (el filtro, los puntos de extensión y el menú de importadores no cambian al agregar casos); Liskov (cada subclase de excepción sustituye a su base y cada importador a ISkillImporter); segregación de interfaces (ISkillImporterProvider expone solo lo que la importación necesita); inversión de dependencias (la aplicación y los plugins dependen de SkillImporters.Abstractions). De GRASP [4]: Information Expert (las reglas en Tournament y Battle), Creator (Tournament crea inscripciones y rondas), Pure Fabrication (BattleFactory, AuditLogger, TransactionRunner) y Protected Variations (los puntos de extensión).

Las excepciones de dominio suben sin try/catch hasta un único ExceptionFilter, que responde con el código de la base y el cuerpo { status, error, message, details }; cualquier otra da 500 sin detalles. Los catch nuevos traducen EF en DataAccess (conflicto de versión a ConcurrentModification, índice único al 409 del motivo), anotan cada rechazo en SkillImportService e ignoran un plugin roto en el cargador.

## 6.3. Extensibilidad

- **Importadores por reflection** (guía para terceros en docs/extensibilidad.md). El tercero referencia solo SkillImporters.Abstractions, implementa ISkillImporter y copia su dll a Plugins/. En cada pedido, PluginSkillImporterProvider lee como bytes solo las dll nuevas o modificadas, sin bloquear el archivo, e instancia los tipos que implementan ISkillImporter. Usa bytes y no un AssemblyLoadContext propio [10] para que el contrato se cargue una sola vez: con dos copias, el ISkillImporter del plugin sería otro tipo y el menú quedaría vacío. Un plugin roto se ignora, y el front arma el formulario con los parámetros declarados.
- **ELO extensible.** Una regla nueva es un dato que crea el Administrador. Una fórmula nueva es una clase que implementa IEloCalculator registrada en Program.cs; BattleService le pasa Calculate a Battle.Resolve, que no cambia.

## 6.4. Impacto de los cambios del Obligatorio 2

@tab-impacto resume las clases agregadas y modificadas desde v1.0, sin migraciones; no se eliminó ninguna. El front es todo nuevo y el cuadro gráfico es solo front (5.2).

Tabla: Clases agregadas y modificadas por assembly {#tab-impacto}
<!-- cols: 16,49,35 -->
| Assembly | Agregadas | Modificadas |
|---|---|---|
| Domain | EloRule, AuditLog, AuditEntityType | Tournament (regla, Suspend, Resume, token), Battle (K al resolver), TournamentStatus, User (token) |
| Exceptions | ConcurrentModification, EloRuleNameAlreadyExists, EloRuleNotFound, SkillImporterNotFound, SkillImportSourceUnreadable, TournamentSuspended, TournamentNotSuspended | – |
| IBusinessLogic | IAuditLogService, IAuditLogger, IEloRuleService, ISkillImportService, ISkillImporterProvider, PlayerTurnBattle, SkillCreation, SkillImportResult | IBattleService, IEloCalculator (recibe K), IRoundService, ISkillService, ITournamentService |
| BusinessLogic | AuditLogger, AuditLogService, AuditDescription, TournamentAuditDescription, EloRuleService, SkillImportService, PluginSkillImporterProvider | BattleService, RoundService, SkillService, TournamentService, UserService, StandardEloCalculator |
| IDataAccess | IAuditLogRepository, IEloRuleRepository, ITransactionRunner, TurnBattleData | ITournamentRepository |
| DataAccess | AuditLogRepository, EloRuleRepository, InMemoryEloRuleRepository, TransactionRunner | FarmeORTContext, TournamentRepository, SkillRepository, UserRepository, InMemoryTournamentRepository |
| Models | Records de AuditLogs, EloRules y SkillImporters; SessionUserResponse, PlayerTurnBattleResponse, BattleOpponentResponse, PlayerTurnBattlesQuery | SkillRequest, TournamentRequest, SetTournamentStatusRequest; responses de sesión y torneos |
| WebApi | AuditLogsController, EloRulesController, PlayerBattlesController (indicador de turno), SkillImportersController | Rounds, Sessions, Skills y TournamentsController; ExceptionFilter; Program |
| SkillImporters.* | Los tres assemblies | – |

## 6.5. Las cuatro mejoras sobre el diseño del Obligatorio 1

1. **Concurrencia optimista.** En el Obligatorio 1, dos requests simultáneos podían superar el cupo o fallar dos veces una batalla. Ahora Tournament y User tienen un token renovado en cada Update, el fallo se guarda en un único SaveChanges y un índice único filtrado impide la inscripción Aceptada duplicada; el conflicto es un 409 más de la jerarquía (OCP).

2. **El ELO como regla parametrizada.** K = 32 era una constante de StandardEloCalculator; ahora es un dato de EloRule que IEloCalculator recibe. Lo que cambia en ejecución (el K) es un dato y lo que cambia por código (la fórmula), una Strategy (OCP, DIP).

3. **Plugins con contrato aislado.** El contrato no referencia la solución, así un cambio en Skill no rompe plugins de terceros; SkillCreation unificó el alta manual y la importada en un camino que valida; y la reflection quedó detrás de ISkillImporterProvider, por lo que SkillImportService se prueba con un proveedor simulado (DIP, OCP, CRP).

4. **Visibilidad del torneo unificada.** Rondas y obligatorias tenían su propia lectura y el anónimo veía las de un torneo Cancelado; ahora reutilizan ITournamentService.GetDetail(id, viewer), con una única política, y se eliminaron dos métodos de servicio (DRY, Information Expert).

# 7. Métricas de diseño

## 7.1. Valores

NDepend 2027.1.1 [11] midió los once assemblies productivos compilados en Release (@tab-metricas, @fig-metricas). Cuenta el acoplamiento en tipos, y Ce incluye los del framework. H = (R + 1) / N es la cohesión relacional, A la proporción de tipos abstractos, I = Ce / (Ca + Ce) la inestabilidad y D = |A + I − 1| / √2 la distancia a la secuencia principal.

Tabla: Métricas por assembly (NDepend) {#tab-metricas}
<!-- cols: 34,9,9,9,9,10,10,10 -->
| Assembly | Ca | Ce | H | A | I | D | D' |
|---|---|---|---|---|---|---|---|
| Exceptions | 43 | 4 | 0,93 | 0,00 | 0,09 | 0,65 | 0,91 |
| Domain | 125 | 62 | 1,48 | 0,00 | 0,33 | 0,47 | 0,67 |
| IBusinessLogic | 55 | 42 | 0,49 | 0,54 | 0,43 | 0,02 | 0,03 |
| IDataAccess | 31 | 30 | 0,20 | 0,90 | 0,49 | 0,28 | 0,39 |
| SkillImporters.Abstractions | 13 | 20 | 0,80 | 0,20 | 0,61 | 0,14 | 0,19 |
| Models | 30 | 69 | 0,57 | 0,00 | 0,70 | 0,21 | 0,30 |
| BusinessLogic | 1 | 194 | 0,26 | 0,00 | 0,99 | 0,00 | 0,01 |
| DataAccess | 1 | 183 | 1,07 | 0,00 | 0,99 | 0,00 | 0,01 |
| WebApi | 0 | 250 | 1,55 | 0,00 | 1,00 | 0,00 | 0,00 |
| SkillImporters.Json / .Xml | 0 | 46 / 45 | 1,00 | 0,00 | 1,00 | 0,00 | 0,00 |

![Abstracción frente a inestabilidad de cada assembly](metricas/abstraccion-inestabilidad.png){#fig-metricas width=7}

## 7.2. Análisis por principio

**Distancia y abstracciones estables (SAP).** Ocho assemblies están sobre la secuencia principal o cerca (D ≤ 0,21): las implementaciones son concretas e inestables, lo esperado para código que nadie usa, e IBusinessLogic (A = 0,54, I = 0,43) está casi sobre la recta y cumple SAP. IDataAccess (0,28) se desvía hacia lo abstracto: es casi todo interfaces (A = 0,90) y su Ce cuenta tipos de Domain y del framework (I = 0,49); se acepta porque es el contrato que invierte la dependencia hacia DataAccess. Exceptions (0,65) y Domain (0,47), concretos y estables, están en la zona de dolor. Se aceptan: Exceptions crece agregando clases y sus bases no cambian, y abstraer Domain con interfaces sería especulativo. El costo es real: el Obligatorio 2 modificó Tournament y Battle y eso recompiló a sus clientes.

**Dependencias estables (SDP).** Se va de lo inestable a lo estable: WebApi (1,00) → BusinessLogic (0,99) → IBusinessLogic (0,43) → Domain (0,33) → Exceptions (0,09). La excepción aparente, IBusinessLogic → SkillImporters.Abstractions (0,61), es efecto del framework: dentro de la solución el contrato no depende de nada, así que su inestabilidad real es 0.

**Clausura común (CCP).** Los importadores la cumplen: un formato nuevo cambia un solo assembly. Las capas la sacrifican a favor de la independencia: las reglas de ELO tocaron ocho assemblies.

**Reuso común (CRP).** SkillImporters.Abstractions tiene solo los cinco tipos que todo importador usa. IBusinessLogic la cumple a medias: quien solo quiere IEloCalculator arrastra los doce servicios.

**Cohesión (H).** Es baja en los contratos (IDataAccess 0,20, IBusinessLogic 0,49) porque sus interfaces no se usan entre sí, y en BusinessLogic (0,26), cuyos servicios son independientes. WebApi (1,55) está en el rango que recomienda NDepend (1,5 a 4,0) y Domain (1,48), en el borde.

## 7.3. Fábrica de software y qué se cambiaría

Podrían reutilizarse el contrato de importadores con su cargador (con un parámetro de tipo cargaría cualquier plugin), Exceptions con ExceptionFilter, la auditoría con ITransactionRunner y el core/ del front. Se cambiaría: separar IBusinessLogic en contratos de servicio y de extensión (CRP), llevar el cargador y el filtro de errores a assemblies propios y registrar la DI por assembly con implementaciones internal.

# 8. Pruebas, uso de IA y bitácora

## 8.1. Pruebas

Backend y API se hicieron con TDD inside-out: primero la entidad, después el servicio con Moq y al final el controller y la integración, con un commit rojo de un solo test, un verde mínimo y el refactor aparte; cada error F1 a F5 empezó con un test que lo reproducía. Hay 1436 tests en MSTest: Domain 246, BusinessLogic 492, DataAccess 183 (Sqlite en memoria, con tests de concurrencia entre dos contextos), WebApi 489 (unitarios e integración con WebApplicationFactory) e importadores 26. Los tests de plugins compilan importadores con Roslyn para probar dependencias faltantes. Postman queda como regresión (765 requests). El front no lleva TDD: se verificó con ng build y recorriendo cada pantalla contra la API real con cada rol. El anexo B analiza la cobertura. El video muestra de 1.9 el flujo normal y el abandono; sus rechazos (ganador sin elegir o que no participa y comentario fuera de 10 a 500 caracteres) se prueban en el dominio (BattleVerdictTests: CommentShorterThanTenCharsThrows, CommentLongerThanFiveHundredCharsThrows y WinnerOutsideTheBattleThrows), en BattlesControllerTests (PostVerdictWithoutWinnerIdThrows) y en la carpeta battles de Postman; los dos del formulario se muestran en la demo en vivo.

## 8.2. Uso de IA generativa

Los tres usaron IA, y todo cambio entró por un pull request revisado por otro integrante con build, tests y formato en verde. @tab-ia cuenta los commits coautorados.

Tabla: Herramientas de IA en el Obligatorio 2 {#tab-ia}
<!-- cols: 18,22,60 -->
| Integrante | Herramienta y modelo | Propósito y partes |
|---|---|---|
| Manuel García Conde | Claude Code (Claude Opus 5.5, Fable 5.2 y Sonnet 5.5) y Codex | Exploración de alternativas, generación de código y de pruebas, refactoring, revisión de PR y documentación. Partes: plan y tickets, reglas de ELO, plugins, suspender y reanudar, front base, cuadro gráfico, diagramas Astah por su API, esta documentación y la edición del video de la demo, narrado con una voz sintética (edge-tts). Sus más de 420 commits son coautorados: unos 400 con Claude y 24 con Codex. |
| Juan Manuel Ciapessoni | Codex (GPT-6) | Exploración de alternativas, generación de código y de pruebas, refactoring y documentación. Partes: concurrencia (F1), visibilidad (F4), auditoría, consulta de torneos y pantallas del front. 112 de sus 216 commits son coautorados. |
| Juan Manuel Rodríguez | OpenCode (Big Pickle) y Codex | Exploración de alternativas, generación de pruebas y de código y documentación. Parte: bloqueos de un torneo Suspendido. 8 de sus 22 commits son coautorados, todos de esa parte. |

CLAUDE.md y AGENTS.md, con el mismo contenido, fijan la arquitectura, las convenciones, las reglas de TDD, el contrato de la API y el flujo de trabajo; también se usaron el plan del Obligatorio 2, los tickets de Jira con su checklist, skills y la memoria de Claude Code. Lo generado se revisó como cualquier código: Codex señaló en una review que el logout borraba el token aunque la revocación fallara; Claude propuso exigir kFactor para no crear reglas con K = 0 por omisión; la review del PR #50 quitó dos métodos que un arreglo hecho con Codex dejó sin uso; y en concurrencia y en la base de auditoría (PR #53, commits d9a36ab y 1bc29c0) se documentó qué no tuvo rojo propio en lugar de reescribir el historial.

## 8.3. Bitácora de decisiones de diseño

docs/bitacora-resumida.md resume las quince decisiones principales en el formato de la letra y docs/bitacora-de-diseno.md es el registro completo, con cerca de cien entradas fechadas; @tab-bitacora resume las del Obligatorio 2.

Tabla: Decisiones principales del Obligatorio 2 {#tab-bitacora}
<!-- cols: 17,40,21,22 -->
| Decisión | Alternativas y elección | Conceptos y evidencia | IA |
|---|---|---|---|
| D1. Qué es una regla de ELO | Un dato, una Strategy por regla o ambas: un dato con nombre y K, porque se crea en ejecución. | OCP, Strategy. EloRuleServiceTests. | Plan de Manuel; Claude exigió kFactor. |
| D4 y D5. Contrato y carga de plugins | Contrato aislado o referenciar Domain; LoadFrom, bytes o AssemblyLoadContext: contrato aislado y bytes. | DIP, OCP. PR #49. | Claude propuso los bytes; Codex, las dependencias propias. |
| D3. Auditoría | Decorators, interceptor de SaveChanges o logger explícito: logger con transacción compartida. | Atomicidad, SRP. PR #53. | Codex; la review exigió responsable. |
| D6. Concurrencia | rowversion, Guid propio o bloqueo pesimista: Guid, que también funciona en Sqlite. | Optimistic Offline Lock. PR #51. | Codex propuso; se aceptó. |
| D9. Suspensión | Endpoints de acción o el PATCH de estado; guard en controllers o en la entidad: PATCH y Tournament.EnsureIsNotSuspended, con 409 TournamentSuspended. | Experto en información. PR #76 y #85. | Claude propuso el motivo opcional en SetStatus; Codex y OpenCode, el guard. |
| D7, D8, D10. Base del front | Material o Bootstrap; localStorage o sessionStorage; frontend/ o src/: Bootstrap solo CSS, sessionStorage y frontend/. | SPA, Nielsen. PR #46. | Claude propuso Bootstrap solo CSS. |
| Cuadro gráfico | Árbol con líneas o columnas; campeón en el backend o derivado: columnas sin líneas y campeón derivado en el front. | Componente presentacional. PR #86. | Claude; se descartaron las líneas. |

# Referencias bibliográficas

[1] P. B. Kruchten, "The 4+1 View Model of architecture," IEEE Software, vol. 12, no. 6, pp. 42–50, nov. 1995.

[2] E. Gamma, R. Helm, R. Johnson y J. Vlissides, Design Patterns: Elements of Reusable Object-Oriented Software. Reading, MA, EE. UU.: Addison-Wesley, 1994.

[3] R. C. Martin, Agile Software Development: Principles, Patterns, and Practices. Upper Saddle River, NJ, EE. UU.: Prentice Hall, 2002.

[4] C. Larman, Applying UML and Patterns, 3.ª ed. Upper Saddle River, NJ, EE. UU.: Prentice Hall, 2004.

[5] E. Evans, Domain-Driven Design: Tackling Complexity in the Heart of Software. Boston, MA, EE. UU.: Addison-Wesley, 2003.

[6] M. Fowler, Patterns of Enterprise Application Architecture. Boston, MA, EE. UU.: Addison-Wesley, 2002.

[7] Microsoft, "Filters in ASP.NET Core," Microsoft Learn. [En línea]. Disponible: https://learn.microsoft.com/aspnet/core/mvc/controllers/filters. [Accedido: 7 oct. 2026].

[8] Microsoft, "Entity Framework Core," Microsoft Learn. [En línea]. Disponible: https://learn.microsoft.com/ef/core/. [Accedido: 7 oct. 2026].

[9] J. Nielsen, "10 Usability Heuristics for User Interface Design," Nielsen Norman Group. [En línea]. Disponible: https://www.nngroup.com/articles/ten-usability-heuristics/. [Accedido: 17 nov. 2026].

[10] Microsoft, "About System.Runtime.Loader.AssemblyLoadContext," Microsoft Learn. [En línea]. Disponible: https://learn.microsoft.com/dotnet/core/dependency-loading/understanding-assemblyloadcontext. [Accedido: 17 nov. 2026].

[11] NDepend, "Code Metrics Definitions," NDepend. [En línea]. Disponible: https://www.ndepend.com/docs/code-metrics. [Accedido: 16 nov. 2026].

# Anexo A. Cambios de la API en el Obligatorio 2

El contrato completo, recurso por recurso y con ejemplos reales, está en docs/especificacion-api.md; este anexo lista solo lo que cambió respecto del Obligatorio 1. Se mantienen la base /api/v1, JSON en camelCase con enums como texto, el token opaco en Authorization sin Bearer, la frontera 400/409 y el cuerpo de error único { status, error, message, details }. En lo que ya existía, el login suma user a su respuesta, los torneos suman eloRule y exigen eloRuleId al crear o modificar, y las correcciones F4 y F5 alinean sus endpoints con el resto del contrato: 404 al anónimo y 401 con token inválido en los subrecursos de un torneo Cancelado, y 403 al jugador que no participa.

Tabla: Resumen de cambios de la API {#tab-api-resumen}
<!-- cols: 32,52,16 -->
| Endpoint | Cambio | Origen |
|---|---|---|
| POST /sessions | La respuesta agrega user { id, nickname, role } para que el front arme el menú y los guards. | Front |
| GET y POST /elo-rules; GET y PUT /elo-rules/{id} | Nuevos (@tab-api-nuevos). | Reglas de ELO |
| POST /tournaments y PUT /tournaments/{id} | eloRuleId obligatorio (400 si falta, 404 EloRuleNotFound si no existe). PUT acepta una fecha de inicio pasada. | Reglas de ELO, F2 |
| GET /tournaments y /tournaments/{id}, respuestas de escritura | Agregan eloRule { id, name, kFactor } y, si está Suspended, suspensionReason. El filtro status admite Suspended. | Reglas de ELO, Suspendido |
| PATCH /tournaments/{id} | Admite { status: Suspended, reason } y { status: InProgress } del Organizador dueño (@tab-api-nuevos). Cancelar, del Administrador, también desde Suspended. | Suspendido |
| GET /tournaments/{id}/rounds y /mandatory-skills | Misma visibilidad que el detalle: 404 al anónimo en un Cancelado, 401 con token inválido y Cache-Control: no-store. | F4 |
| PUT /tournaments/{id}/mandatory-skills | Conserva una obligatoria ya desactivada; solo exige activas a las nuevas. | F3 |
| GET /battles y /battles/{id} | El jugador que se retiró antes de jugar recibe 403 NotBattleParticipant. | F5 |
| POST /battles/{id}/turns y /verdict | 409 TournamentSuspended con el motivo si el torneo está Suspendido. El fallo usa el K de la regla del torneo. | Suspendido, reglas de ELO |
| POST /tournaments/{id}/rounds; PATCH y PUT /tournaments/{id}; PUT /tournaments/{id}/mandatory-skills | Con el torneo Suspended responden códigos que ya existían: generar una ronda y finalizar, 409 TournamentNotInProgress; modificar el torneo o sus obligatorias, 409 TournamentNotOpen. | Suspendido |
| Escrituras sobre torneos y usuarios | 409 ConcurrentModification ante una escritura concurrente; 409 PlayerAlreadyRegistered también desde el índice único. | F1 |
| GET /skill-importers; POST /skill-importers/{name}/imports | Nuevos (@tab-api-nuevos). | Importación |
| GET /audit-logs | Nuevo (@tab-api-nuevos). Las altas, modificaciones y cambios de estado de skills y torneos se auditan sin cambiar sus respuestas. | Auditoría |
| GET /players/me/battles | Nuevo (@tab-api-nuevos). | Indicador de turno |
| PUT /users/{id} | Cambiar la contraseña revoca todas las sesiones del usuario. | Seguridad |

Tabla: Endpoints nuevos: request y responses {#tab-api-nuevos}
<!-- cols: 28,34,38 -->
| Endpoint y rol | Request | Responses |
|---|---|---|
| GET /elo-rules y GET /elo-rules/{id}<br>Administrador | Header Authorization. | 200 [ { id, name, kFactor } ] o la regla · 401 · 403 · 404 EloRuleNotFound |
| POST /elo-rules y PUT /elo-rules/{id}<br>Administrador | Authorization y Content-Type: application/json. Body { name: 3 a 30 caracteres, único sin distinguir mayúsculas; kFactor: entero de 0 a 64, obligatorio }. | 201 con Location, o 200 · 400 Validation · 401 · 403 · 404 EloRuleNotFound (PUT) · 409 EloRuleNameAlreadyExists |
| PATCH /tournaments/{id} (suspender)<br>Organizador dueño | Body { status: "Suspended", reason: 10 a 200 caracteres }. | 200 con suspensionReason · 400 Validation · 401 · 403 Forbidden o NotTournamentOrganizer · 404 · 409 TournamentNotInProgress |
| PATCH /tournaments/{id} (reanudar)<br>Organizador dueño | Body { status: "InProgress" }. | 200 sin suspensionReason · 401 · 403 · 404 · 409 TournamentNotSuspended |
| GET /skill-importers<br>Administrador | Header Authorization. | 200 [ { name, parameters: [ { name, label, type: "Text", required } ] } ], vacío si no hay plugins · 401 · 403 |
| POST /skill-importers/{name}/imports<br>Administrador | Path name exacto. Body { arguments: { parámetro: texto } }; en JSON y XML, path es una ruta en el servidor. | 200 { imported, rejected: [ { position, code, reason } ] }, también si se rechazan todas · 400 Validation o SkillImportSourceUnreadable · 401 · 403 · 404 SkillImporterNotFound |
| GET /audit-logs<br>Administrador | Query entityName (Skill o Tournament), entityId (id de esa entidad), from y to (fecha y hora local ISO 8601, from < to; incluye from y excluye to), todos obligatorios. | 200 [ { id (del registro), occurredAt, entityName, entityId, description, responsibleUser } ] del más reciente al más antiguo · 400 Validation · 401 · 403 |
| GET /players/me/battles?myTurn=true<br>Jugador | Header Authorization; myTurn opcional, solo true. | 200 [ { id, tournamentId, tournamentName, round, opponent: { playerId, nickname } } ], solo de torneos En curso, con Cache-Control: no-store · 400 Validation · 401 · 403 |

# Anexo B. Informe de cobertura

Se midió sobre el código final de develop con dotnet test FarmeORT.slnx --settings .runsettings --collect:"XPlat Code Coverage" (1436 tests, todos en verde) y ReportGenerator 5.5.12. .runsettings excluye los proyectos de test y las migraciones, que son código generado, y Program, que solo compone la aplicación, está excluido con el atributo ExcludeFromCodeCoverage. El mismo informe se publica como comentario en cada pull request. El total de la tabla suma las líneas y ramas contadas de todos los assemblies; el resumen del comentario promedia los porcentajes por assembly, y por eso muestra 99,99 % y 99,23 %.

Tabla: Cobertura por assembly {#tab-cobertura}
<!-- cols: 40,20,20,20 -->
| Assembly | Líneas | Ramas | Clases |
|---|---|---|---|
| Domain | 100 % (568/568) | 100 % (220/220) | 13 |
| BusinessLogic | 99,8 % (848/849) | 97,8 % (233/238) | 22 |
| DataAccess | 100 % (512/512) | 97,2 % (35/36) | 17 |
| WebApi | 100 % (223/223) | 96,4 % (27/28) | 25 |
| Models | 100 % (391/391) | 100 % (66/66) | 43 |
| Exceptions, IBusinessLogic, IDataAccess | 100 % (103/103) | sin ramas | 65 |
| SkillImporters (Abstractions, Json, Xml) | 100 % (71/71) | 100 % (10/10) | 4 |
| **Total** | **99,9 % (2716/2717)** | **98,8 % (591/598)** | **189** |

@tab-cobertura-clases detalla las clases de las funcionalidades prioritarias del Obligatorio 1 y las nuevas del Obligatorio 2; todas, salvo TournamentAuditDescription, tienen 100 % de líneas.

Tabla: Cobertura por clase de las funcionalidades prioritarias y de lo nuevo {#tab-cobertura-clases}
<!-- cols: 40,24,18,18 -->
| Clase (assembly) | Funcionalidad | Líneas | Ramas |
|---|---|---|---|
| Tournament (Domain) | 1.5, 2.3, 2.5, Suspendido | 100 % (199/199) | 100 % (76/76) |
| Registration (Domain) | 1.5 | 100 % (11/11) | 100 % (2/2) |
| RegistrationService | 1.5 | 100 % (50/50) | 94,4 % (34/36) |
| Battle (Domain) | 1.8, 1.9 | 100 % (85/85) | 100 % (32/32) |
| BattleParticipant (Domain) | 1.9 | 100 % (18/18) | 100 % (2/2) |
| BattleService | 1.8, 1.9 | 100 % (69/69) | 100 % (18/18) |
| StandardEloCalculator | 1.9 | 100 % (6/6) | sin ramas |
| Skill (Domain) | 2.2 | 100 % (52/52) | 100 % (16/16) |
| SkillService | 2.2, importación | 100 % (85/85) | 100 % (6/6) |
| Round (Domain) | 2.5 | 100 % (22/22) | 100 % (8/8) |
| RoundService | 2.5 | 100 % (50/50) | 100 % (12/12) |
| EloPairingStrategy, BattleFactory | 2.5 | 100 % (16/16) | 100 % (4/4) |
| TournamentService | 2.3, 2.5, Suspendido | 100 % (188/188) | 97,7 % (43/44) |
| TournamentRepository (DataAccess) | todas | 100 % (65/65) | 83,3 % (5/6) |
| EloRule (Domain) | Reglas de ELO | 100 % (21/21) | 100 % (12/12) |
| EloRuleService, EloRuleRepository | Reglas de ELO | 100 % (44/44) | 100 % (4/4) |
| SkillImportService | Importación | 100 % (46/46) | 100 % (22/22) |
| PluginSkillImporterProvider | Importación | 100 % (48/48) | 100 % (6/6) |
| JsonSkillImporter, XmlSkillImporter | Importación | 100 % (64/64) | 100 % (10/10) |
| AuditLog (Domain) | Auditoría | 100 % (27/27) | 100 % (10/10) |
| AuditLogger, AuditLogService, AuditDescription | Auditoría | 100 % (53/53) | 100 % (24/24) |
| TournamentAuditDescription | Auditoría | 96 % (24/25) | 80 % (8/10) |
| AuditLogRepository, AuditLogQuery (Models) | Auditoría | 100 % (41/41) | 100 % (8/8) |
| TransactionRunner (DataAccess) | Auditoría, concurrencia | 100 % (44/44) | 100 % (12/12) |
| FarmeORTContext (DataAccess) | Concurrencia, todas | 100 % (163/163) | 100 % (10/10) |
| PlayerTurnBattlesQuery (Models) | Indicador de turno | 100 % (14/14) | 100 % (10/10) |
| EloRules, SkillImporters, AuditLogs y PlayerBattlesController | Ob2 | 100 % (24/24) | sin ramas |

Falta cubrir una línea y siete ramas:

- TournamentAuditDescription (una línea y dos ramas): el brazo por defecto del switch sobre TournamentStatus, inalcanzable porque los cinco estados tienen su texto, y la descripción de una regla de ELO que ya no existe, imposible porque las reglas no se borran.
- TournamentService y ExceptionFilter (una rama cada uno): el organizador inexistente incluso entre los dados de baja y un tipo de excepción cuyo nombre no termina en Exception. Ya estaban en el Obligatorio 1 y son defensivas.
- RegistrationService (dos ramas): una combinación del predicado compuesto de la consulta de inscripciones (1.6) que no se ejercita.
- TournamentRepository (una rama): una de las cuatro combinaciones del filtro que devuelve a Unchanged los usuarios que el grafo del torneo adjuntó como referencia.

**Efectividad de las pruebas.** La cobertura casi total no prueba por sí sola que los tests detecten errores: solo dice que el código se ejecutó. Lo que da confianza es cómo se escribieron. Con TDD, cada test se vio fallar antes de existir el código que lo hace pasar, así que verifica un comportamiento y no solo recorre líneas; el historial tiene un commit rojo por test, con las excepciones que declara 8.2. Los cinco errores del Obligatorio 1 empezaron con un test que los reproducía, y en el Obligatorio 1 una mutación de las guardas de valores límite (< por <=) confirmó que los tests de bordes la detectaban. Las reglas se prueban en tres niveles (dominio sin dobles, servicios con Moq e integración de punta a punta con WebApplicationFactory) y la concurrencia, con dos contextos sobre la misma base Sqlite.

Los límites son claros. La cobertura se mide con Sqlite y repositorios en memoria, no con SQL Server; esa diferencia la cubre la colección de Postman (765 requests y 2015 aserciones contra SQL Server Express), que no suma a este informe. El front no tiene pruebas automáticas, como admite la letra, y se verificó a mano. Y el 100 % no evitó errores: con esa cobertura apareció el punto duplicado al citar un motivo de suspensión que terminaba en punto (OD2-160), que se corrigió con su test rojo. La cobertura mide ejecución, no casos: la protección viene de pensar los casos límite, no de la cifra.
