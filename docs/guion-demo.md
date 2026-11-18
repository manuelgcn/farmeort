# Guion de la demo al cliente — FarmeORT (OD2-147)

Video único en YouTube, de **hasta 15 minutos** (objetivo: 13:30), grabado desde la SPA Angular por una persona que usa la aplicación. El mismo recorrido sirve para la demo en vivo de la defensa.

Criterios del foro (17/11):
- se narra en términos del negocio;
- no aparecen código, IDE, terminal, Postman, Swagger ni DevTools;
- no se usa Playwright;
- los datos ya están cargados;
- la aplicación está desplegada en Release, "como si fuera producción" (respuesta del 17/11, 11:43). Se graba sobre IIS, nunca con `ng serve` ni `dotnet run`.

Todos los IDs, nombres y mensajes de este guion salen de la base `Datos/sql/FarmeORT-datos.sql` recién cargada. Se verificaron el 17/11/2026 con un ensayo completo contra la API, la misma que usa la SPA, y recorriendo en la SPA el registro, el inicio con el indicador de turno, el panel de lanzar y el cuadro del torneo. Los IDs de la base no cambian. Los que se crean durante el video, como la batalla de la ronda 2 del Aniversario, dependen del orden de los bloques.

## Antes de grabar (10 min)

1. **Cerrar la sesión** que haya quedado en `http://localhost:8080` con **Salir**, antes de reinstalar: después de recargar la base, el token guardado ya no sirve.
2. **Desplegar en Release y cargar los datos.** Con el repo al día con `develop`, clic derecho en `Datos\instalar-iis.cmd` → **Ejecutar como administrador**. Hace todo:
   - publica en IIS la API (puerto 5193) y la SPA (puerto 8080) de `Aplicación/`, compiladas en Release;
   - recrea la base con datos;
   - copia `Datos\importacion` a `C:\inetpub\wwwroot\importacion\`, la ruta que usa el paso 5.3.

   Cada ensayo cambia los datos: volver a ejecutarlo antes de grabar. Si IIS ya quedó instalado y solo hay que recargar la base, alcanza con `Datos\cargar-con-datos.cmd`, respondiendo **N** a levantar la API.
3. **Comprobar** `http://localhost:8080`: el listado de torneos muestra 9 torneos. La SPA llama a la API por la IP de la máquina, que el instalador escribe al desplegar. Si la IP cambió, por ejemplo con otra red, volver a ejecutar `instalar-iis.cmd`.
4. **Navegador.**
   - Chrome en ventana nueva, a pantalla completa, zoom 110 % y sin otras pestañas.
   - Notificaciones de Windows en "No molestar".
5. **Grabador.** Pantalla completa a 1920 × 1080 y micrófono probado.
6. **Tener a mano** esta hoja y la tabla de usuarios. La contraseña de todos los jugadores es la misma.

Los tiempos son una estimación. Si la demo pasa de 14:00, recortar en este orden: 4.11, 3.7, el segundo filtro de 1.1 y la edición del usuario en 5.1.

| Rol | Email | Contraseña | Nickname |
|---|---|---|---|
| Administradora | `admin@farmeort.local` | `AdminPassword#123` | LuciaHerrera |
| Organizador | `organizador@farmeort.local` | `OrganizerPassword#123` | MartinPereira |
| Jugadora con historia | `valentina@farmeort.local` | `PlayerPassword#123` | ValeAura |
| Jugador nuevo (se registra en el video) | `tomas@farmeort.local` | `TomasBenitez#2026` | TomiAura |

## Recorrido

Los tiempos son de inicio de cada bloque. **Hacer** es lo que se ve en pantalla; **Decir**, la narración; entre comillas, el mensaje que muestra la aplicación.

### 0. Apertura — 0:00 (30 s)

- **Hacer:** pantalla de inicio sin sesión.
- **Decir:** "FarmeORT organiza torneos de batallas de aura: dos jugadores se turnan para lanzar skills, como gestos, bailes o memes, y el organizador decide quién farmeó más aura. Hay tres roles: Jugador, Organizador y Administrador. Cualquiera puede ver los torneos y el ranking sin registrarse."

### 1. Visitante sin cuenta — 0:30 (1:30)

1. **Torneos (1.3).**
   - **Hacer:** abrir **Torneos**. Filtrar por **Estado: En curso** y pulsar **Filtrar**; después **Limpiar**, filtrar por **Skill obligatoria: Six-Seven** y pulsar **Filtrar**.
   - **Decir:** "Se ven los torneos abiertos, en curso, suspendidos y finalizados, con su cupo, el organizador y la regla de ELO. La Copa del Sur está suspendida y muestra el motivo. Los cancelados no se le muestran al público."
2. **Detalle y cuadro (1.3 y cuadro gráfico).**
   - **Hacer:** abrir **Gran Final de Aura 2026** y bajar hasta **Cuadro del torneo**.
   - **Decir:** "El detalle trae las skills obligatorias, los jugadores y el cuadro completo: tres rondas, quién ganó cada batalla y la campeona, CamiStare."
3. **Ranking (2.6 y regla con K = 0).**
   - **Hacer:** abrir **Ranking**. Elegir **Torneo: Exhibición Solidaria**.
   - **Decir:** "El ranking ordena por ELO y cuenta victorias y derrotas. En la Exhibición Solidaria se jugó con la regla Exhibición, de K = 0: las batallas cuentan como ganadas y perdidas, pero el ELO no se movió."
4. **Registro de jugador (1.2).**
   - **Hacer:** **Registrarme como jugador**. Completar Tomás, Benítez, `valentina@farmeort.local`, TomiAura, contraseña `tomas123` y nacimiento en 2015. Pulsar **Crear cuenta**: se marcan la contraseña y la edad. Corregir a `TomasBenitez#2026` y a 2005, y volver a pulsar.
   - **Se ve:** "El email ya está en uso."
   - **Hacer:** cambiar el email a `tomas@farmeort.local` y pulsar **Crear cuenta**.
   - **Se ve:** "Tu cuenta fue creada. Ya podés ingresar con tu email y contraseña."
   - **Decir:** "El registro valida la contraseña, la edad mínima de 13 años y que el email y el nickname no estén usados. El jugador empieza con ELO 1200."

### 2. Jugador nuevo: TomiAura — 2:00 (1:45)

1. **Login (1.1).**
   - **Hacer:** **Ingresar** con `tomas@farmeort.local` y una contraseña equivocada.
   - **Se ve:** "Credenciales inválidas." No dice si falló el email o la contraseña.
   - **Hacer:** ingresar con la contraseña correcta.
2. **Inscripción sin las obligatorias (1.5 \*).**
   - **Hacer:** **Torneos** → **Copa Nuevos Talentos**, con 7 de 8 lugares ocupados → **Inscribirme**.
   - **Se ve:** "Faltan en el repertorio del jugador las skills obligatorias del torneo con id: 1, 2."
3. **Repertorio (1.4).**
   - **Hacer:** **Mis skills** → **Declarar una skill**. Mostrar que Harlem Shake figura como **Inactiva** y no se puede elegir. Declarar Six-Seven con nivel 3, Aura Farming Stare con nivel 2 y Griddy con nivel 4.
   - **Decir:** "Cada jugador arma su repertorio con nivel de dominio. Las skills inactivas no se pueden declarar, y las ya declaradas no vuelven a aparecer."
4. **Inscripción que completa el cupo (1.5 \*, valor límite).**
   - **Hacer:** volver a **Copa Nuevos Talentos** → **Inscribirme**.
   - **Se ve:** "Estás inscripto en este torneo." El cupo queda en 8 de 8.
   - **Hacer:** pulsar **Inscribirme** otra vez.
   - **Se ve:** "El jugador TomiAura ya está inscripto en el torneo."
5. **Torneo lleno y torneo empezado (1.5 \*).**
   - **Hacer:** **Copa Relámpago** → **Inscribirme**.
   - **Se ve:** "El torneo ya tiene cubierto su cupo de 4 jugadores."
   - **Hacer:** **Torneo Aniversario FarmeORT** → **Inscribirme**.
   - **Se ve:** "Solo se puede inscribir a un torneo Abierto."
   - **Hacer:** **Salir**.

### 3. Jugadora con historia: ValeAura — 3:45 (2:15)

1. **Indicador de turno (Ob2).**
   - **Hacer:** ingresar con `valentina@farmeort.local`. En **Inicio** aparece "Te toca lanzar 2 batallas": Liga de los Jueves y Torneo Aniversario.
   - **Decir:** "Al entrar, la jugadora ve en qué batallas de todos sus torneos le toca lanzar. La Copa del Sur no aparece porque está suspendida."
2. **Lanzar con obligatorias pendientes (1.8 \*).**
   - **Hacer:** **Ir a batalla** de Liga de los Jueves (batalla #17). Se ven los 5 turnos jugados y el aviso "Te quedan tantas skills obligatorias pendientes como turnos: solo podés lanzar obligatorias". El selector solo ofrece Six-Seven y Aura Farming Stare.
   - **Decir:** "Las obligatorias del torneo tienen que salir en las cuatro skills de cada jugador. Como le quedan dos turnos y dos obligatorias, la aplicación solo le deja lanzar esas. Tampoco ofrece skills ya usadas ni skills que no tiene en el repertorio."
   - **Hacer:** lanzar Six-Seven. El turno pasa a MartuVibes.
   - **Hacer:** elegir Aura Farming Stare y pulsar **Lanzar** otra vez.
   - **Se ve:** "No es el turno del jugador 4 en la batalla 17."
3. **Último turno (1.8 \*, valor límite).**
   - **Hacer:** **Inicio** → **Ir a batalla** del Torneo Aniversario (batalla #21, 7 de 8 turnos). Lanzar Moonwalk.
   - **Se ve:** la batalla pasa a **En arbitraje**.
   - **Decir:** "Con el octavo lanzamiento, la batalla queda esperando el fallo del organizador."
4. **Torneo suspendido (Ob2).**
   - **Hacer:** **Batallas** → Torneo: Copa del Sur → **Filtrar** → batalla #14 → elegir Six-Seven → **Lanzar**.
   - **Se ve:** "No se puede lanzar una skill mientras el torneo está Suspendido. Motivo: Corte de luz en la sede; se retoma cuando vuelva la energía."
5. **Quitar skills (1.4).**
   - **Hacer:** **Mis skills** → quitar Six-Seven.
   - **Se ve:** "No se puede quitar la skill: es obligatoria en un torneo no finalizado ni cancelado en el que el jugador tiene una inscripción aceptada."
   - **Hacer:** quitar Chill Guy: se quita.
6. **Inscripciones (1.6) y cancelación (1.5 \*).**
   - **Hacer:** abrir **Inscripciones**: solo aparecen las suyas. Abrir **Liga Nocturna** → **Cancelar inscripción** → confirmar.
   - **Decir:** "La jugadora puede retirarse mientras el torneo siga Abierto."
7. **Historial de batallas (1.7).**
   - **Hacer:** **Batallas** → Torneo: Gran Final de Aura 2026 → **Filtrar** → abrir la batalla #1.
   - **Decir:** "El detalle muestra la secuencia de skills, el comentario del fallo y el ELO que ganó o perdió cada uno."
   - **Hacer:** **Salir**.

### 4. Organizador: MartinPereira — 6:00 (3:15)

1. **Skills obligatorias (2.4).**
   - **Hacer:** ingresar con `organizador@farmeort.local` → **Torneos** → **Liga Nocturna** → **Gestionar skills obligatorias**. Marcar Griddy → guardar.
   - **Se ve:** "Jugadores inscriptos que no tienen todas las skills obligatorias en su repertorio: MartuVibes, FacuBeatbox, JuliChill, LucasCroco."
   - **Hacer:** desmarcar Griddy, marcar Harlem Shake, que figura como Inactiva → guardar.
   - **Se ve:** "La skill 5 está inactiva y no puede ser obligatoria en un torneo."
   - **Hacer:** desmarcar Harlem Shake, marcar Tralalero Tralala → guardar: queda asociada, porque los cuatro inscriptos la tienen.
2. **Ronda con cupo incompleto (2.5 \*).**
   - **Hacer:** en Liga Nocturna, **Generar ronda** → confirmar.
   - **Se ve:** "Las inscripciones Aceptadas deben completar el cupo del torneo."
3. **Primera ronda (2.5 \*).**
   - **Hacer:** **Copa Nuevos Talentos** (8 de 8 gracias a TomiAura) → **Generar ronda**.
   - **Se ve:** el torneo pasa a **En curso**, con 4 batallas y quién empieza cada una.
   - **Decir:** "Se empareja por ELO, el primero contra el último, y empieza el de mayor ELO. Desde ahora no se aceptan inscripciones."
4. **Ronda con batallas sin resolver (2.5 \*).**
   - **Hacer:** **Torneo Aniversario FarmeORT** → **Generar ronda**.
   - **Se ve:** "No se puede generar una ronda mientras existan batallas sin resolver."
5. **Fallar una batalla (1.9 \* y ELO).**
   - **Hacer:** abrir la batalla #22, MartuVibes contra PauGroove, En arbitraje.
   - **Solo en la demo en vivo** (el video publicado no muestra estos dos rechazos): pulsar **Fallar batalla** sin elegir ganador, y se ve "Elegí el ganador."; después elegir PauGroove y escribir el comentario "Ganó bien", de 9 caracteres, y se ve "El comentario debe tener entre 10 y 500 caracteres…"
   - **Hacer:** elegir PauGroove, escribir "Cerró con un Griddy impecable y mucha presencia escénica." y confirmar.
   - **Se ve:** PauGroove pasa de 1200 a 1216 y MartuVibes de 1200 a 1184.
6. **Ganarle a un rival de más ELO (1.10).**
   - **Hacer:** batalla #21, NicoGriddy contra ValeAura, que quedó En arbitraje en el bloque 3. Fallar a favor de ValeAura con el comentario "Remontada en los últimos turnos: el Moonwalk final convenció al jurado."
   - **Se ve:** ValeAura pasa de 1184 a 1201, es decir +17, y NicoGriddy de 1200 a 1183.
   - **Decir:** "Ganarle a alguien mejor rankeado da más puntos."
7. **Segunda ronda y abandono (2.5 \* y 1.9 \*).**
   - **Hacer:** volver al torneo → **Generar ronda**. Se crea la ronda 2: CamiStare contra ValeAura y DiegoRayo contra PauGroove.
   - **Hacer:** abrir desde el listado de la ronda 2 la batalla de DiegoRayo y PauGroove. En el ensayo fue la #29.
   - **Se ve:** "La batalla sigue Pendiente: fallarla registra el abandono del rival."
   - **Hacer:** fallar a favor de DiegoRayo con el comentario "PauGroove no se presentó a jugar la batalla."
8. **Finalizar antes de tiempo (2.5 \*).**
   - **Hacer:** **Finalizar torneo**.
   - **Se ve:** "No se puede finalizar un torneo con batallas sin resolver."
9. **Final y campeón (2.5 \* y regla Competitivo).**
   - **Hacer:** **Desafío de Campeones**, con la regla Competitivo de K = 40 → batalla #19, la final En arbitraje. Fallar a favor de AguMoonwalk con el comentario "Final de alto nivel: el Moonwalk obligatorio salió perfecto." Después, **Finalizar torneo**.
   - **Se ve:** el torneo queda Finalizado con campeona AguMoonwalk, que sube de 1234 a 1252, y el cuadro completo.
   - **Decir:** "Cada torneo usa su regla. Con K = 40 la victoria vale más que con la Estándar."
10. **Suspender y reanudar (Ob2).**
    - **Hacer:** **Liga de los Jueves** → **Suspender torneo** con el motivo "Lluvia".
    - **Se ve:** "El motivo de la suspensión debe tener entre 10 y 200 caracteres."
    - **Hacer:** escribir "Se cortó internet en el club; seguimos el jueves que viene" → confirmar: queda Suspendido.
    - **Hacer:** **Reanudar** → vuelve a En curso.
    - **Decir:** "Mientras está suspendido no se puede lanzar, fallar, generar rondas ni finalizar."
11. **Consultas del organizador (1.6 y 1.7).**
    - **Hacer:** **Inscripciones**: solo aparecen las de sus torneos. **Salir**.

### 5. Administradora: LuciaHerrera — 9:15 (4:00)

1. **Usuarios (2.1).**
   - **Hacer:** ingresar con `admin@farmeort.local` → **Usuarios** → buscar por nickname "vale".
   - **Hacer:** **Crear usuario**: Ignacio Torres, `sofia@farmeort.local`, NachoTorres, `IgnacioTorres#2026`, 1992, rol Organizador.
   - **Se ve:** "El email ya está en uso."
   - **Hacer:** cambiar el email a `ignacio@farmeort.local` → crear. Editarlo y cambiar el apellido a "Torres Vidal".
   - **Hacer:** eliminar a BrunoCabrera: se elimina.
   - **Hacer:** eliminar a ValeAura.
   - **Se ve:** "No se puede eliminar el usuario porque tiene batallas sin resolver."
   - **Hacer:** eliminar a SofiMendez.
   - **Se ve:** "El usuario organiza un torneo no finalizado ni cancelado."
2. **Catálogo de skills (2.2 \*).**
   - **Hacer:** **Catálogo** → filtrar por categoría Meme.
   - **Hacer:** **Nueva skill** con código `SKB`: el formulario lo marca, porque el mínimo es de 5 caracteres.
   - **Hacer:** código `SKIBIDI`, nombre Skibidi, descripción "Muy corta", categoría Baile, dificultad 3 → guardar.
   - **Se ve:** "La descripción de la skill debe tener entre 20 y 300 caracteres."
   - **Hacer:** código `sixseven` y una descripción válida.
   - **Se ve:** "Ya existe una skill con el código 'sixseven'." El código no distingue mayúsculas.
   - **Hacer:** código `SKIBIDI` y la descripción "Movimientos de cabeza y hombros al ritmo de la canción del inodoro cantante." → guardar: se crea.
   - **Hacer:** **Modificar** y subir la dificultad a 4. Después **Desactivar**: queda Inactiva.
3. **Importar skills (Ob2).**
   - **Hacer:** **Importar skills**. El menú muestra los importadores JSON y XML.
   - **Decir:** "Cada importador es un plugin: para sumar un formato nuevo alcanza con copiar su archivo en la carpeta Plugins, sin tocar la aplicación."
   - **Hacer:** elegir JSON, ruta `C:\inetpub\wwwroot\importacion\skills.json` → importar.
   - **Se ve:** 4 importadas y 9 rechazadas, cada una con su posición, código y motivo: código corto, código con símbolos, sin nombre, descripción corta, categoría inexistente, dificultad fuera de rango o en letras, código repetido en el archivo y `sixseven`, que ya existe en el catálogo.
4. **Reglas de ELO (Ob2).**
   - **Hacer:** **Reglas de ELO** → **Nueva regla** "competitivo".
   - **Se ve:** "Ya existe una regla de ELO con el nombre 'competitivo'."
   - **Hacer:** "Relámpago" con K = 70: el formulario no deja guardar, porque el máximo es 64. Cambiar a K = 48 → se crea.
   - **Hacer:** modificar Competitivo a K = 36.
   - **Decir:** "Las batallas que se fallen desde ahora usan el K nuevo. Las ya falladas conservan su resultado, como la final del Desafío."
5. **Torneos (2.3).**
   - **Hacer:** **Torneos** → **Crear torneo**: código `FINDEANIO`, Copa Fin de Año, una descripción, organizador NachoTorres y regla Relámpago.
   - **Hacer:** primero cupo 6.
   - **Se ve:** "El cupo del torneo debe ser una potencia de 2 (4, 8, 16, 32 o 64)."
   - **Hacer:** cupo 8 y abrir el calendario de la fecha de inicio.
   - **Se ve:** los días anteriores a hoy no se pueden elegir. Si se escribe la fecha de ayer a mano, el sistema responde "La fecha de inicio del torneo no puede ser anterior a hoy."
   - **Hacer:** fechas válidas → crear.
   - **Hacer:** **Liga Nocturna** → **Editar** → regla Competitivo → guardar.
   - **Hacer:** **Copa del Sur**, Suspendida → **Cancelar torneo** → confirmar.
   - **Decir:** "Un torneo suspendido solo puede volver a En curso, si lo reanuda el organizador, o cancelarse, si lo decide la administración. Al cancelarlo se cancelan sus batallas y sus inscripciones."
6. **Auditoría (Ob2).**
   - **Hacer:** **Auditoría**: Entidad Torneo, ID 4, desde hace 30 días hasta ahora.
   - **Se ve:** cuatro registros, con fecha, usuario y cambio:
     1. "Se creó el torneo 'COPADELSUR'", por LuciaHerrera;
     2. "Abierto → En curso", por MartinPereira;
     3. "En curso → Suspendido. Motivo: Corte de luz…", por MartinPereira;
     4. "Suspendido → Cancelado", por LuciaHerrera, recién.
   - **Hacer:** Entidad Skill, ID 11 (Bombardiro Crocodilo), desde hace 4 meses.
   - **Se ve:** "Se importó la skill 'BOMBARDIRO' con el importador 'JSON'." Las importaciones también quedan auditadas, con el importador usado.
   - **Hacer:** poner la fecha desde después de la fecha hasta.
   - **Se ve:** "La fecha 'from' debe ser anterior a la fecha 'to'."

### 6. Cierre — 13:15 (20 s)

- **Hacer:** **Ranking**.
- **Decir:** "El ranking ya refleja lo jugado hoy: AguMoonwalk subió con el Desafío y ValeAura con su remontada. FarmeORT cubre el ciclo completo: catálogo, torneos, inscripciones, batallas por turnos, fallos con ELO, suspensión, importación de skills y auditoría."

## Cobertura

Funcionalidades de la letra y el paso del guion que las muestra.

| Funcionalidad | Pasos |
|---|---|
| 1.1 Login y logout | 2.1 (credenciales inválidas), Salir al final de cada bloque |
| 1.2 Registro | 1.4 |
| 1.3 Consulta y detalle de torneos | 1.1, 1.2 |
| 1.4 Repertorio | 2.3, 3.5 |
| 1.5 Inscripción \* | 2.2, 2.4, 2.5, 3.6 |
| 1.6 Consulta de inscripciones | 3.6, 4.11 |
| 1.7 Consulta de batallas | 3.7 |
| 1.8 Lanzar skill \* | 3.2, 3.3, 3.4 |
| 1.9 Fallar batalla \* | 4.5, 4.6, 4.7 |
| 1.10 ELO | 4.5, 4.6, 4.9, 1.3 |
| 2.1 Usuarios | 5.1 |
| 2.2 Catálogo de skills \* | 5.2, 2.3 (inactiva) |
| 2.3 Torneos | 5.5 |
| 2.4 Skills obligatorias | 4.1 |
| 2.5 Rondas y finalización \* | 4.2, 4.3, 4.4, 4.7, 4.8, 4.9 |
| 2.6 Ranking | 1.3, 6 |
| Ob2: reglas de ELO | 5.4; la regla de cada torneo en 1.1, 4.9 y 5.5 |
| Ob2: importación de skills | 5.3 |
| Ob2: torneo Suspendido | 1.1, 3.1, 3.4, 4.10, 5.5 |
| Ob2: auditoría | 5.6 |
| Ob2: cuadro del torneo | 1.2, 4.3, 4.9 |
| Ob2: indicador de turno | 3.1 |

Casos elaborados de las funcionalidades `*`, con el criterio de la letra:

| Criterio | Dónde |
|---|---|
| Valores inválidos | descripción corta de skill (5.2); código corto, dificultad fuera de rango y demás rechazos de la importación (5.3); cupo (5.5); K = 70 (5.4) |
| Valores límite | inscripción que completa el cupo (2.4); octavo turno (3.3) |
| Campos vacíos u omitidos | código y categoría de la skill sin completar (5.2) |
| Reglas de negocio | obligatorias (2.2, 3.2), no es su turno (3.2), suspendido (3.4), cupo (2.5, 4.2), batallas sin resolver (4.4, 4.8), abandono (4.7) |
| Alta de existentes | inscripción repetida (2.4), email repetido (1.4), código de skill repetido en la importación (5.3), nombre de regla de ELO repetido (5.4) |
| Baja de inexistentes | No se puede provocar desde la interfaz: solo ofrece lo que existe. Lo cubren los tests y la colección de Postman. |
| Tipos erróneos, body vacío y campos redundantes | Los formularios no permiten enviarlos. Lo cubre la colección de Postman, que no va en el video (foro, 17/11). |

El video publicado se apartó de este guion en algunos pasos; la tabla de casos elaborados refleja lo que muestra el video, y los pasos del recorrido quedan como guion de la demo en vivo. En 5.1 no se intenta el alta con el email repetido. En 5.2 el código se deja vacío en lugar de corto, y el código repetido solo aparece como rechazo de la importación (5.3). En 1.2 el cuadro del torneo apenas asoma: se ve completo recién como Organizador (4.9).

De 1.9, el video publicado muestra el flujo normal (4.5, 4.6 y 4.9) y el abandono (4.7). Los dos rechazos de 4.5, ganador sin elegir (campo vacío) y comentario de 9 caracteres (valor límite), no están en el video y quedan para la demo en vivo. También los cubren los tests (`PostVerdictWithoutWinnerIdThrows` y `CommentShorterThanTenCharsThrows`) y la carpeta `battles` de Postman.

## Después de grabar

1. Subir a YouTube como **No listado**. Verificar el enlace desde una ventana de incógnito, sin sesión.
2. Poner la URL en la portada del PDF (OD2-131).
3. Recargar la base con `Datos\cargar-con-datos.cmd`, para que la defensa arranque con los mismos datos.
