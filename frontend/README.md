# FarmeORT — Frontend Angular

SPA del Ob2. Habla con la API solo por HTTP, con el token en `Authorization`.

## Requisitos y comandos

- **Node 24 LTS** (24.22.0 o mayor dentro de la 24) y **Angular 22.2.3**, fijados en `package.json`. No hace falta el CLI global: `npx ng` usa el del proyecto.
- La API tiene que estar corriendo con el perfil `http` (`http://localhost:5193`). Su CORS ya permite `http://localhost:4200`.

```bash
npm ci            # instala exactamente lo de package-lock.json
npx ng serve      # http://localhost:4200
npx ng build      # obligatorio antes de cada push: el CI de la cátedra no compila el front
```

Usuarios sembrados por la API: `admin@farmeort.local` / `AdminPassword#123` y `organizador@farmeort.local` / `OrganizerPassword#123`. Los jugadores se registran con `POST /players` (o con la pantalla de OD2-118).

## Estructura

```
src/
├── environments/        environment.ts (ng serve) y environment.prod.ts (ng build): única URL de la API
└── app/
    ├── core/            lo transversal, sin pantallas
    │   ├── models/      Session, Role, roleNames y ApiError (el cuerpo de error de la API)
    │   ├── services/    AuthService (token y usuario en sessionStorage) y ErrorService (último rechazo)
    │   ├── interceptors/auth.interceptor (agrega el token) y error.interceptor (muestra el rechazo; 401 → login)
    │   └── guards/      roleGuard(...roles)
    ├── shared/          componentes de UI reutilizables (ErrorAlertComponent)
    ├── layouts/         MainLayoutComponent: menú según el rol, alerta de errores y <router-outlet>
    ├── features/        una carpeta por funcionalidad: components/, services/, models/ y <feature>.routes.ts
    ├── app.routes.ts    una línea lazy por funcionalidad
    └── app.config.ts    HttpClient con los dos interceptores
```

Convenciones (las del teórico del curso): un componente o servicio por archivo, archivos `nombre.tipo.ts` (`skill-list.component.ts`), clases con sufijo (`SkillListComponent`), template y estilos en archivos aparte si pasan de 3 líneas, sin `any`. UI con las clases de **Bootstrap 5.3** (solo CSS, sin su JS): tablas, formularios, alertas, botones y spinners.

## Receta de pantalla

Ejemplo completo con el catálogo de skills (`GET /skills`, público, y la desactivación del Administrador). Se repite igual para cada funcionalidad.

**0. Rama.** `git checkout develop && git pull && git checkout -b feature/OD2-XX-slug`. El contrato sale de `docs/especificacion-api.md`; si el endpoint todavía no está mergeado, la pantalla se hace contra el contrato.

**1. Modelo** — `features/skills/models/skill.model.ts`, igual a la respuesta de la API:

```ts
export interface Skill {
  id: number;
  code: string;
  name: string;
  description: string;
  category: 'Gestual' | 'Vocal' | 'Baile' | 'Meme';
  difficulty: number;
  isActive: boolean;
}
```

**2. Servicio** — `features/skills/services/skill.service.ts`. La URL sale siempre de `environment.apiUrl`; el token lo agrega el interceptor.

```ts
@Injectable({ providedIn: 'root' })
export class SkillService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/skills`;

  getAll(): Observable<Skill[]> {
    return this.http.get<Skill[]>(this.url);
  }

  setActive(id: number, isActive: boolean): Observable<Skill> {
    return this.http.patch<Skill>(`${this.url}/${id}`, { isActive });
  }
}
```

**3. Componente** — `features/skills/components/skill-list/skill-list.component.ts`. El estado que llega por HTTP va en `signal`s, con carga, vacío y error.

```ts
@Component({
  selector: 'app-skill-list',
  templateUrl: './skill-list.component.html',
})
export class SkillListComponent implements OnInit {
  private readonly skillService = inject(SkillService);
  protected readonly auth = inject(AuthService);

  readonly skills = signal<Skill[]>([]);
  readonly loading = signal(true);
  readonly failed = signal(false);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.failed.set(false);
    // El rechazo (message y details) lo muestra el interceptor de errores.
    this.skillService.getAll().subscribe({
      next: (skills) => {
        this.skills.set(skills);
        this.loading.set(false);
      },
      error: () => {
        this.failed.set(true);
        this.loading.set(false);
      },
    });
  }

  deactivate(skill: Skill): void {
    if (!confirm(`¿Desactivar la skill ${skill.name}?`)) {
      return;
    }
    this.skillService.setActive(skill.id, false).subscribe({
      next: () => this.load(),
      error: () => undefined, // El interceptor ya mostró el motivo.
    });
  }
}
```

`skill-list.component.html`:

```html
<h1 class="h3 mb-3">Skills</h1>

@if (loading()) {
  <div class="spinner-border" role="status"><span class="visually-hidden">Cargando…</span></div>
} @else if (failed()) {
  <button type="button" class="btn btn-outline-primary" (click)="load()">Reintentar</button>
} @else if (skills().length === 0) {
  <p class="text-body-secondary">No hay skills.</p>
} @else {
  <table class="table table-hover">
    <thead>
      <tr><th>Código</th><th>Nombre</th><th>Estado</th><th></th></tr>
    </thead>
    <tbody>
      @for (skill of skills(); track skill.id) {
        <tr>
          <td>{{ skill.code }}</td>
          <td>{{ skill.name }}</td>
          <td>{{ skill.isActive ? 'Activa' : 'Inactiva' }}</td>
          <td>
            @if (auth.user()?.role === 'Administrator' && skill.isActive) {
              <button type="button" class="btn btn-sm btn-outline-danger" (click)="deactivate(skill)">
                Desactivar
              </button>
            }
          </td>
        </tr>
      }
    </tbody>
  </table>
}
```

**4. Rutas y guard** — `features/skills/skills.routes.ts` declara las pantallas de la funcionalidad y el rol de cada una:

```ts
export const skillsRoutes: Routes = [
  { path: '', component: SkillListComponent },
  { path: 'new', component: SkillFormComponent, canActivate: [roleGuard('Administrator')] },
];
```

y `app.routes.ts` suma **una sola línea** lazy dentro de `children` del layout:

```ts
{ path: 'skills', loadChildren: () => import('./features/skills/skills.routes').then((m) => m.skillsRoutes) },
```

`roleGuard()` sin argumentos exige solo sesión; `roleGuard('Player', 'Organizer')` exige uno de esos roles. Sin sesión manda al login; con otro rol, al inicio. Si la funcionalidad tiene una sola pantalla, alcanza con `loadComponent` (como `login` en `app.routes.ts`).

**5. Menú.** El ítem ya está en `menuItems` de `layouts/main-layout/main-layout.component.ts` con sus roles; si cambia la ruta o los roles, se ajusta esa línea.

**6. Errores.** El interceptor muestra `message` y `details` de cualquier rechazo arriba de la pantalla y, ante un 401, limpia la sesión y manda al login. Por eso la pantalla **no** vuelve a mostrar el error. **Todo `subscribe` tiene su callback `error`**, aunque solo corte la carga: si falta, Angular deja un `ERROR` en la consola. Las validaciones del formulario replican los límites de la letra, pero el backend sigue siendo la fuente de verdad.

**7. Cambios de estado.** Cancelar, suspender o desactivar piden confirmación (`confirm(...)`) antes de llamar a la API. Los estados se muestran con nombres en español (`roleNames` es el ejemplo para los roles).

**8. Antes del push.** `npx ng build` sin errores; recorrer la pantalla contra la API real con cada rol involucrado, y como anónimo si es pública; consola sin errores; captura o GIF en el PR.

## Despliegue en IIS

1. `npx ng build` genera `dist/farmeort/browser/`, con `web.config` (la regla de rewrite de la guía de la cátedra) ya copiado desde `public/`. Ese contenido va a la carpeta del sitio (`C:\inetpub\wwwroot\farmeort`) y a `Aplicación/` en la entrega. IIS necesita el URL Rewrite Module.
2. URL de la API: lo más simple es ponerla en `environment.prod.ts` antes del build. Si hay que cambiarla después, como dice la guía, el texto `localhost:5193/api/v1` aparece una sola vez, pero en un `chunk-*.js` y no en `main-*.js`, porque las rutas son lazy. Se busca en todos los `.js` de la carpeta.
3. El origen del front (`http://<ip>:<puerto>`, sin barra final) se agrega a `Cors:AllowedOrigins` del `appsettings.json` publicado de la API.

## Login y registro (OD2-118)

`/login` y `/register` son públicas para visitantes sin sesión. El registro no inicia sesión automáticamente: muestra una confirmación y el enlace para ingresar. Reutiliza Bootstrap, el layout, `anonymousGuard` y la alerta global de `message` y `details`. No hay listado que requiera un estado vacío: el estado inicial es el formulario sin completar.

### Levantar el proyecto existente

Desde la raíz del repositorio, con Node **24.22.0 o superior de la rama 24** y npm disponibles:

```powershell
cd frontend
npm ci
npx ng serve
```

Abrir `http://localhost:4200/login`. En otra terminal, desde la raíz, se necesitan **SDK .NET 10**, la herramienta `dotnet-ef` 10 y **SQL Server accesible** (por defecto la instancia `.\SQLEXPRESS`). No hace falta Docker si SQL Server está instalado; un contenedor SQL Server es una alternativa y requiere un motor Docker operativo.

```powershell
dotnet restore FarmeORT.slnx
dotnet ef database update --project src/FarmeORT.DataAccess --startup-project src/FarmeORT.WebApi
dotnet run --project src/FarmeORT.WebApi --launch-profile http
```

Si la instancia es distinta, configurar `ConnectionStrings__FarmeORT` en el entorno local, sin editar ni publicar credenciales. La migración requiere una base accesible y permisos. La API escucha en `http://localhost:5193`; la SPA usa `http://localhost:5193/api/v1`, definido en `src/environments/environment.ts` y `environment.prod.ts`. CORS ya permite `http://localhost:4200`.

Verificación de compilación desde `frontend/`:

```powershell
npx ng build --configuration production
```

No hay script `test`, target Angular de tests ni runner de pruebas frontend configurado en este corte.

### Recorrido visual para revisión

1. Abrir `/login`: dos campos, botón Ingresar y enlace Registrate como jugador. Ir a registro y volver a login.
2. En registro, completar y abandonar campos inválidos: nombre de espacios, apellido de 2 caracteres, email inválido, nickname con espacios, contraseña corta o sin cada categoría y nacimiento hace menos de 13 años. Deben aparecer mensajes bajo los campos y el envío debe estar deshabilitado. Probar también los límites válidos (3/25, 3/20, 15/25 y cumpleaños 13).
3. Usar datos ficticios únicos, contraseña que cumpla las reglas y edad válida. Crear cuenta: durante el envío se deshabilita el formulario y aparece Registrando; al recibir 201 se muestra confirmación y enlace Ingresar. No se envían rol ni ELO. El backend asigna Player/ELO 1200; el repertorio no recibe altas durante el registro. La respuesta de registro no contiene las skills: para comprobarlas, ingresar y consultar `GET /api/v1/players/me/skills`, que debe devolver `[]`.
4. Repetir con email duplicado y luego nickname duplicado: la alerta superior debe mostrar el motivo de la API. Un rechazo 400 también muestra `message` y, cuando existen, `details`; los campos permanecen para corregir. La UI impide enviar contraseñas inválidas; comprobar ese rechazo del servidor mediante un cliente HTTP de pruebas.
5. Ingresar con contraseña incorrecta: debe mostrarse Credenciales inválidas. Con la correcta, verificar el nickname y menú Jugador; recargar debe conservar la sesión de la pestaña. Con sesión, `/login` y `/register` redirigen al inicio. Repetir navegación con los demás roles cuando se disponga de cuentas de prueba.
6. Pulsar Salir: en Network debe verse `DELETE /api/v1/sessions` con `Authorization` sin Bearer y respuesta 204. Deben desaparecer la sesión de sessionStorage y las opciones privadas. Reutilizar el token revocado en un cliente HTTP debe responder 401. Un fallo de red durante logout conserva la sesión para reintentar; un 401 la limpia mediante el interceptor.
7. Revisar la consola y probar ancho móvil. Con la API detenida, el rechazo debe indicar que no se pudo conectar y permitir reintentar.

### Archivos y comparación con React

- `features/auth/components/register/register.component.html` define la estructura visual (equivalente al JSX); su `.ts` contiene el modelo del formulario, validación de edad, patrones, envío y señales de carga/éxito. `[(ngModel)]` enlaza el input con el objeto y `NgForm` reúne las validaciones, en lugar de escribir un `onChange` por campo.
- `features/auth/models/player.model.ts` tipa request y respuesta. `features/auth/services/player.service.ts` hace `POST /players` con `HttpClient`, inyectado en el componente: cumple el papel de un módulo de acceso HTTP en React.
- `core/services/auth.service.ts` ya maneja login/logout y el estado con signals y sessionStorage (similar a un store/context compartido). Los interceptores adjuntan el token y traducen errores a la alerta del layout.
- `app.routes.ts` define rutas lazy, con `anonymousGuard`; los guards de rol y el menú existentes se conservan. Es comparable a las rutas y restricciones de React Router.

## OD2-119 — Listado público de torneos, incremento 1

**Estado vigente al cierre del 06/11/2026:** los incrementos 1, 2, 3A y 3B tienen aceptación interna del coordinador. La review formal de Manuel/Rodríguez sigue pendiente. Los cortes de verificación siguientes conservan su contexto histórico; las menciones a revisiones pendientes en esos cortes no revocan las aceptaciones internas posteriores. La matriz final distingue la integración real de la presentación con fixtures.

El menú **Torneos** abre `/tournaments`, sin guard de autenticación o rol. La ruta lazy carga un componente standalone con FormsModule, signals y Bootstrap. `features/tournaments/models/tournament.model.ts` tipa el resumen y los filtros; `services/tournament.service.ts` consulta `GET /tournaments` usando `environment.apiUrl` y los interceptores existentes.

La tabla conserva código, nombre, descripción, fechas ISO de calendario, cupo, cantidad de inscripciones aceptadas y nombre del organizador tal como llegan de la API. Los estados actuales se muestran como Abierto, En curso, Finalizado y Cancelado; el incremento 3B prepara además la lectura de Suspendido. La API decide la visibilidad: no se filtran Cancelados por seguridad en el cliente. El incremento 2 incorpora el enlace del nombre al detalle y el 3A muestra la regla ELO real del torneo. La integración real de suspensión sigue pendiente del contrato backend compatible.

### Filtros y navegación

- Nombre, estado, fecha desde/hasta y skill obligatoria se combinan con los parámetros reales `name`, `status`, `from`, `to` y `mandatorySkillId`. Los valores vacíos no se envían.
- Las fechas viajan como `AAAA-MM-DD`, sin convertirlas a `Date` ni aplicar zona horaria. Se permite un solo extremo o ambos iguales. Desde posterior a hasta se rechaza antes de consultar. El servidor resuelve la superposición del período.
- El selector reutiliza `SkillService.getAll()` sin filtro `active`, incluye inactivas y las identifica como tales. Si el catálogo no contiene un id aplicado mediante URL, se conserva y muestra `Skill #id`; no se elimina silenciosamente el filtro.
- **Filtrar** guarda la búsqueda aplicada en query params. Escribir en el formulario solo modifica el borrador. **Reintentar** consulta los filtros aplicados; **Limpiar** borra filtros y query params. Recargar o usar Atrás/Adelante restaura la búsqueda desde la URL. Una URL con estado, fechas o id inválidos muestra un rechazo local y permite corregir o limpiar.
- Carga, vacío y error son estados distintos. Una nueva búsqueda cancela el HTTP anterior y las suscripciones se cierran al salir. El interceptor/layout muestra `message` y `details`; el componente ofrece reintento, también independiente para el catálogo de skills.

### Verificación de este corte y recorrido pendiente

El 05/11/2026 pasó el build productivo con `node node_modules/@angular/cli/bin/ng.js build --configuration production` (Node 24.22.2), junto con la comprobación Prettier de los archivos afectados y whitespace. No hay runner de tests frontend configurado ni se atribuyen ciclos TDD a este cambio.

En el navegador real, como anónimo y con la API no disponible, se comprobaron el destino del menú, presentación del formulario y error central de conexión, Filtrar/Limpiar/Reintentar, combinación de nombre/estado/fechas, rango igual e invertido, extremo desde sin hasta, recarga de query params y separación del borrador. La consola consultada no registró una excepción Angular; el fallo de navegación inicial al servidor Angular todavía inaccesible se distinguió de la pantalla ya cargada.

**Verificación real posterior, 05/11/2026.** El error inicial 4060 se resolvió siguiendo la indicación del usuario: se confirmó en solo lectura que `FarmeORT` no existía, se aplicaron las 13 migraciones existentes con `dotnet ef database update --project src/FarmeORT.DataAccess --startup-project src/FarmeORT.WebApi --no-build`, después de compilar, y se inició la API con el perfil `http`. Se creó la base `FarmeORT` de SQLEXPRESS; `FarmeORT_Dev_JMC` no fue el destino. No se generaron migraciones ni se cambió el backend.

Se prepararon datos identificados QA119 mediante la API real, persistidos en SQL Server: tres torneos (uno cancelado), una skill histórica inactiva, otra activa, un jugador y una inscripción aceptada. En navegador, el anónimo vio dos torneos y cada rol autenticado vio tres; el filtro Cancelado devolvió vacío para anónimo y el torneo correspondiente para Jugador, Organizador y Administrador. Fechas, textos, cupo, conteos 1/0 y organizador coincidieron con las respuestas reales.

También se comprobaron nombre, estado, skill inactiva, desde y hasta por separado; combinación de los cinco filtros, rango igual en el último día del torneo (superposición inclusiva), rango invertido rechazado localmente, vacío real, limpiar, recarga y Atrás/Adelante. Al detener y reiniciar la API, Reintentar recuperó Gamma con la URL aplicada aunque el borrador decía «Alfa sin aplicar». La consulta final de logs del navegador devolvió cero errores/advertencias registrados. No se usaron respuestas HTTP simuladas. La aceptación humana sigue pendiente.

El siguiente recorrido queda como guía de regresión. Las comprobaciones de solapamiento, `details` no vacíos y móvil se completaron en el cierre documentado más abajo; la aceptación humana sigue pendiente:

1. Anónimo, Jugador, Organizador y Administrador: abrir desde el menú y directamente por URL; contrastar cada columna y conteo con la respuesta real. Confirmar que el anónimo no recibe Cancelados, incluso filtrándolos, y que los perfiles autenticados conservan la visibilidad autorizada por el servidor.
2. Cada filtro individual y todos combinados, incluyendo una skill inactiva asociada a un torneo histórico. Probar desde, hasta, ambos iguales, rango por superposición y nombre sin coincidencias. Confirmar estado vacío real.
3. Editar el borrador sin aplicar, reintentar y recargar: la URL y búsqueda aplicada deben conservarse. Probar Atrás/Adelante, limpiar y recuperar el servicio tras un error real. Verificar `message` y `details` de rechazos con cuerpo de API.
4. Con red lenta, iniciar dos búsquedas sucesivas y comprobar que la primera no reemplaza a la segunda. Revisar carga, tabla con datos, ancho móvil y consola; conservar una captura de los resultados reales para la revisión del ticket.

### Cierre de verificación del incremento 1

Se reutilizaron FarmeORT y los datos QA119 existentes, sin recrear bases ni modificar FarmeORT_Dev_JMC. No hubo cambios de implementación, backend o migraciones.

- **Consultas solapadas:** un proxy Node temporal en loopback:5193 reenviaba a la misma API real en localhost:5194. Programó una demora de 15 segundos para entregar el HTTP 200 real de A (`name=Alfa`). Durante esa espera se aplicó B (`name=Gamma`), sin demora. El registro muestra A recibida y retenida, B entregada y la conexión A cancelada por el navegador antes de vencer la demora. Tabla, URL y filtros aplicados terminaron en Gamma. A no se entregó después; se conservó la desuscripción del componente, que es el comportamiento esperado. No se fabricaron respuestas ni se desactivó la protección para forzar un resultado antiguo.
- **Error real con varios detalles:** exclusivamente para la búsqueda de prueba `name=QA119DETAILS`, el proxy agregó `status=InvalidQA119`, `from=not-a-date` y `mandatorySkillId=not-an-int` antes de reenviar. La validación de modelos de la API respondió HTTP 400 con `message` y tres `details`. El cuerpo se devolvió sin modificaciones: el mensaje visible y los tres elementos de la alerta coincidieron exactamente con la respuesta real. Esta intervención no forma parte del flujo habitual del formulario.
- **Móvil:** viewport configurado en 390 × 844, con área de captura de 375 × 812. Controles, botones y errores legibles y dentro del ancho disponible. La página midió 375 px de ancho frente a `innerWidth=390`; la tabla, 760 px dentro de un contenedor de 351 px. Se recorrió horizontalmente con teclado de `scrollLeft=0` a `409`, accediendo a las columnas finales de cupo, aceptados y organizador sin ensanchar la página.
- **Capturas corregidas:** la imagen anterior identificada como Administrador mostraba Inicio y no acreditaba ese listado. Se reemplazó con `/tournaments`, sesión real `AdminFarmeORT (Administrador)` y las tres filas QA119. Se renovó la captura anónima con Alfa/Gamma. Se inspeccionaron los archivos guardados, además del DOM. La herramienta entregó imágenes JPEG; se codificaron como PNG sin recortar ni reescalar.

El [registro HTTP](../docs/evidencias/od2-119/verificacion-http.jsonl) conserva las solicitudes y respuestas reales de esas dos pruebas, sin credenciales. El proxy fue detenido y la API se restauró directamente en localhost:5193; la instancia temporal de 5194 se detuvo y se restableció el viewport. La sesión de Administrador usada para la captura se cerró. No se repitieron builds ni suites porque solo cambiaron documentación y evidencia; whitespace y enlaces locales comprobados. No se detectó un defecto de implementación. Este recorrido no certifica todos los dispositivos o condiciones de red; la revisión del incremento sigue pendiente.

| Evidencia revisada | Captura |
|---|---|
| Administrador, `/tournaments`, tres torneos | [Listado Administrador corregido](../docs/evidencias/od2-119/od2-119-listado-api-real.png) |
| Anónimo, Alfa/Gamma, sin Cancelados | [Listado anónimo](../docs/evidencias/od2-119/od2-119-listado-anonimo-real.png) |
| Móvil, controles y botones | [Controles](../docs/evidencias/od2-119/od2-119-movil-controles.png) |
| Móvil, extremo derecho de la tabla poblada | [Últimas columnas](../docs/evidencias/od2-119/od2-119-movil-columnas-finales.png) |
| Móvil, mensaje y tres detalles reales | [Error de validación](../docs/evidencias/od2-119/od2-119-movil-error-details.png) |

## OD2-119 — Detalle público, incremento 2

`/tournaments/:id` es una ruta pública lazy. El nombre en el listado abre el detalle conservando los filtros **aplicados**, aunque el formulario tenga un borrador distinto. Esos filtros viajan en query params del detalle y Volver al listado los recupera incluso después de recargar o abrir ese enlace directamente. Sin query params se vuelve al listado sin filtros.

`TournamentDetail` extiende el resumen, reutiliza `Skill` para las obligatorias y conserva `players` y `rounds` completos: rondas, batallas, participantes, `eloBefore`, `playsFirst` y `winnerId` nullable. Los modelos reflejan `TournamentDetailResponse` y `Models/Rounds`; no se consulta cada batalla por separado. La vista solo muestra los jugadores `Accepted` y su `players[].elo` actual; los `Eliminated` permanecen en el objeto recibido para el cuadro futuro, sin aparecer ni contarse como aceptados. El conteo general sigue siendo `acceptedRegistrations` de la API. Las obligatorias históricas inactivas se muestran como Inactiva, sin descartarlas.

### Carga y presentación

- `TournamentDetailComponent` valida el id como entero positivo dentro de Int32 antes del GET. Observa `paramMap`, limpia datos anteriores y cancela la consulta al cambiar el id, reintentar o destruirse. Diferencia carga, identificador inválido, 404 y otros errores, y reutiliza alerta/interceptores centrales. El 404 local es el mismo para inexistente y Cancelled anónimo; no intenta descubrir su estado mediante otra petición.
- `TournamentOverviewComponent` recibe `tournament: TournamentDetail` mediante input requerido y solo presenta los datos. No consulta HTTP ni muta colecciones. El filtro Accepted es una proyección de presentación, no una modificación del modelo completo.
- `load()` es el punto concreto de recarga del contenedor. En sus tickets, los futuros componentes emitirán `updated = output<void>()` únicamente tras confirmar una escritura exitosa; el contenedor enlazará `(updated)="load()"`. Los errores no emiten éxito y siguen mostrando el rechazo central. No hay registro dinámico de extensiones, componentes vacíos ni botones de acciones anticipadas.

| Futuro componente | Datos de entrada desde el detalle y notificación |
|---|---|
| Inscripción (OD2-123) | id, status, cupo/conteo, mandatorySkills y players del mismo `TournamentDetail`; sesión desde AuthService. Tras inscripción/cancelación confirmada, `updated`. |
| Obligatorias (OD2-122) | id, status, organizerId y mandatorySkills; tras guardar, `updated`. |
| Rondas (OD2-127) | id, status, players completos y rounds; tras generar/finalizar, `updated`. |
| Cuadro (OD2-129) | rounds completos y players, sin GET por batalla. `eloBefore` es histórico; `players[].elo`, actual. El cuadro no se implementa aquí. |
| Suspensión (OD2-111/109) | 3B aporta `TournamentStatusComponent`, con entradas `status` y `suspensionReason`, ya usado por listado/detalle. OD2-111 agregará sus acciones sin duplicar esta lectura; tras una transición confirmada, `updated` recargará el detalle. El nombre JSON del motivo y la integración backend siguen pendientes. |

La sesión sirve para presentar acciones futuras; no reemplaza la autorización del servidor. Estas salidas y componentes son un contrato de integración documentado, todavía sin callers de escritura implementados.

### Contratos pendientes y verificación

En el corte del incremento 2, el 06/11/2026, se contrastaron DTOs/especificación, `develop` remoto y API real: todavía no había `eloRule` ni `Suspended`/motivo. El ELO **actual del jugador** sí existía. La brecha de regla ELO se resuelve en el incremento 3A documentado abajo; suspensión continúa en una subfase separada, sin ser un bloqueo formal de OD2-119.

Build productivo aprobado (541,51 kB iniciales), Prettier y whitespace comprobados. Sin suites backend ni TDD frontend. Recorrido real en FarmeORT existente, sin recrear bases ni tocar FarmeORT_Dev_JMC:

- Anónimo, Jugador, Organizador y Administrador: detalle poblado accesible. Cancelled (Beta) responde 404 genérico al anónimo y se consulta con los tres roles. Un id inexistente muestra el mismo tipo de 404, sin revelar Cancelled. `abc` se rechaza localmente.
- Alfa conserva obligatoria inactiva y un aceptado. Gamma muestra vacíos reales de obligatorias/jugadores. El enlace desde el listado, recarga y Volver conservaron nombre/estado/skill aplicados.
- Se agregó por la API el torneo separado QA119DETALLE (id 4), cuatro jugadores y tres skills adicionales, conservando Alfa/Beta/Gamma. Tras generar una ronda y resolver una batalla, la respuesta conserva tres Accepted, un Eliminated y dos batallas con ganador/null. La vista muestra tres aceptados; el ganador tiene ELO actual **1216**, frente a `eloBefore=1200`, y el eliminado no aparece como aceptado. Son datos de prueba reales, sin respuestas simuladas ni acciones nuevas en la UI.
- Error/reintento: se detuvo solo la API del chat, se recargó Alfa y se observó error central de conexión. Tras restablecerla, Reintentar recuperó el detalle y conservó su URL/filtros. API quedó nuevamente en 5193.
- Un arnés temporal ignorado instanció la clase real del contenedor una sola vez, con eventos de ActivatedRoute controlados y un adaptador Observable que hace GET reales. Verificó 1→3→4, cancelación de 1, rechazo de 0/-1/abc/fuera de Int32 sin GET y cancelación al destruir; también conservación de eliminados, rondas y ganadores. [Resultado y límite del arnés](../docs/evidencias/od2-119/incremento-2/comprobacion-contenedor.json): no es un recorrido del Router en el navegador ni una prueba del HttpClient real. Complementa, no sustituye, el recorrido UI.
- En viewport 390 × 844, el documento midió 375 px de ancho, con enlace, textos, obligatoria y jugadores legibles, sin overflow global. Capturas de área visible 375 × 812; no se ensayó un teléfono físico. Viewport restaurado y sesión Administrador cerrada. Consulta final de logs del navegador sin errores/advertencias registrados.

| Evidencia | Archivo |
|---|---|
| Administrador, tres aceptados y ELO actual | [Detalle con historial](../docs/evidencias/od2-119/incremento-2/od2-119-detalle-admin.png) |
| Anónimo, obligatoria inactiva y aceptado | [Detalle Alfa](../docs/evidencias/od2-119/incremento-2/od2-119-detalle-alfa.png) |
| Móvil, datos generales y obligatoria | [Vista general](../docs/evidencias/od2-119/incremento-2/od2-119-detalle-movil-general.png) |
| Móvil, obligatoria y tabla de aceptados | [Jugadores](../docs/evidencias/od2-119/incremento-2/od2-119-detalle-movil-jugadores.png) |
| GET real con Eliminated, rounds y winnerId | [Respuesta QA119DETALLE](../docs/evidencias/od2-119/incremento-2/detalle-api-qa119.json) |

Las capturas guardadas se abrieron para comprobar su contenido; se codificaron como PNG sin recortar ni reescalar. Los incrementos 1 y 2 tienen aceptación interna del coordinador; eso no equivale a revisión formal del PR ni a cierre de OD2-119. El siguiente corte es el incremento 3A.

## OD2-119 — Incremento 3A: integración de develop y regla ELO

### Integración y entorno

El PR #54 de OD2-102 se verificó mergeado en `develop` `578703abdfb031bf5821386615adc8b46de8de03`. El merge `c6c7ff865b0fa14d05fb0bb8ecdb1ff7445dd87a` lo incorpora a OD2-119, con `253bfe9` como primer padre y sin reescribir sus commits. Hubo un conflicto al final de la bitácora: se conservaron íntegramente las entradas de OD2-119 y OD2-102. El backend coincide con develop y el frontend previo quedó preservado antes de este cambio.

Se compiló la solución actualizada en Release antes de usar `--no-build`. Aprobó con 12 advertencias existentes y cero errores. También aprobaron 23 pruebas dirigidas (8 de cálculo, 7 de repositorio ELO y 8 de contrato/validación API) y `dotnet format --verify-no-changes`, con su aviso de carga del workspace. Esto no se presenta como una ejecución de la suite completa.

Se verificó el destino efectivo `.\SQLEXPRESS / FarmeORT`, con 13 migraciones, y se guardaron los cuatro detalles QA119 antes de actualizar. Se aplicó únicamente `20261106161116_AddTournamentEloRule`, desde los binarios Release nuevos: agregó la FK obligatoria y asignó la regla 1 a los torneos anteriores. La base quedó con 14 migraciones; no se recreó ni se modificó FarmeORT_Dev_JMC. EF no detectó cambios de modelo pendientes. La API Release se restableció en 5193.

La comparación de los GET anteriores y posteriores, excluyendo solo la nueva propiedad `eloRule`, conservó íntegros los datos de Alfa/Beta/Gamma/Detalle. Antes de agregar fixtures seguían las cinco inscripciones, una ronda y dos batallas. Listado y detalle devolvieron la misma regla `{ id, name, kFactor }` para cada torneo. [Resultado de preservación](../docs/evidencias/od2-119/incremento-3a/preservacion-qa119.json).

### Presentación y verificación real

`shared/models/elo-rule.model.ts` tipa `EloRule`, reutilizado por `TournamentSummary` y, por herencia, `TournamentDetail`. Ambos muestran **Regla ELO del torneo**, con nombre y factor K de la API. La interpolación directa muestra **K = 0**; no hay evaluación por truthiness, sustitución por Estándar/K32 ni recálculo frontend. El ELO actual de jugadores conserva su tabla y etiqueta separadas. No se agregan consultas al catálogo de reglas, administración ni selector de alta/modificación.

Se agregaron por API dos reglas identificadas QA119 (ids 2 y 3, K=0 y K=48) y dos torneos nuevos QA119K0/QA119K48 (ids 5 y 6), conservando los existentes. En el segundo se inscribió al jugador de prueba con ELO 1216. El recorrido real como anónimo, Jugador, Organizador y Administrador verificó ambos factores en listado y detalle, sin fijar los valores de presentación. Recargar el detalle K=0 y volver conservó nombre/estado/desde/hasta aplicados. La regla K=48 y el ELO actual 1216 se mostraron como datos distintos. [Respuestas reales](../docs/evidencias/od2-119/incremento-3a/reglas-api.json) y [recorrido por perfiles](../docs/evidencias/od2-119/incremento-3a/recorrido-ui.json).

Build productivo aprobado (541,51 kB iniciales), Prettier y whitespace comprobados. En viewport 390 × 844, el detalle K=0 se leyó sin overflow; el listado conservó el scroll dentro de la tabla (documento 375 px, tabla 807 en contenedor 351, scrollLeft hasta 456). Las capturas guardadas se abrieron para verificar su contenido y se codificaron como PNG sin recorte/reescalado. Es emulación de ancho, no prueba en teléfono físico. Se restauró el viewport y se cerraron las sesiones de prueba; logs finales del navegador sin errores/advertencias registrados.

| Evidencia | Captura |
|---|---|
| Administrador, listado con K=0 y K=48 | [Listado ELO](../docs/evidencias/od2-119/incremento-3a/od2-119-elo-listado-admin.png) |
| Regla K=48 y jugador con ELO actual 1216 | [Detalle ELO](../docs/evidencias/od2-119/incremento-3a/od2-119-elo-detalle-admin.png) |
| Móvil, detalle K=0 | [Detalle cero](../docs/evidencias/od2-119/incremento-3a/od2-119-elo-detalle-cero-movil.png) |
| Móvil, nueva columna con ambos factores | [Listado móvil](../docs/evidencias/od2-119/incremento-3a/od2-119-elo-listado-movil.png) |

Los incrementos 1, 2 y 3A tienen aceptación interna del coordinador; eso no equivale a review formal ni a cierre del ticket. El siguiente corte 3B prepara la lectura de suspensión, descrita abajo. OD2-109 no se convierte en un bloqueo formal de OD2-119. No se agrega administración de reglas, acciones ajenas ni cambios de cálculo backend.

## OD2-119 — Incremento 3B: lectura de suspensión

### Contrato propuesto y compatibilidad

El 06/11/2026 se releyó [OD2-109](https://manuelgarciaconde.atlassian.net/browse/OD2-109) en Jira: exige `Suspended`, `SuspensionReason` de dominio, lectura pública de estado/motivo y filtro `status=Suspended`. No define el nombre de salida JSON del motivo; `reason` corresponde al PATCH, no acredita el nombre de lectura. Jira seguía en Tareas por hacer, sin comentarios; no se encontró PR titulado OD2-109 ni rama con 109. DTO, enum y especificación de develop remoto conservaban los cuatro estados actuales y no incluían el motivo.

Se propone **`suspensionReason`**, por camelCase de `SuspensionReason`, como `string | null` opcional en `TournamentSummary` y su detalle heredado. **Pendiente de confirmación con el contrato de OD2-109; no es un acuerdo ya obtenido.** No se cambian la especificación backend, DTOs, migraciones ni datos persistidos. No se agregan suspender/reanudar/cancelar ni permisos de esas operaciones.

`TournamentStatus` admite `Suspended` para representación. `TournamentFilterStatus` y `tournamentFilterStatuses` conservan exclusivamente Open/InProgress/Finished/Cancelled: el selector y la validación de query params usan ese contrato reducido. `?status=Suspended` se rechaza localmente antes de consultar; el GET directo de la API real aún devuelve 400 Validation, documentado en [respuesta real](../docs/evidencias/od2-119/incremento-3b/api-real.json). Al integrar un servidor compatible se deberá confirmar el JSON en ambos GET, ampliar el filtro y verificarlo realmente como anónimo y con los tres roles. No se exige esperar a ese backend para presentar/revisar OD2-119.

### Presentación compartida con OD2-111

`TournamentStatusComponent` recibe `status` y `suspensionReason`, sin autenticación ni HTTP. Listado y `TournamentOverviewComponent` lo reutilizan: etiqueta **Suspendido** y motivo visible para todos. Si falta, es null o está vacío se informa **Motivo no informado.**, sin inventar una causa. Fuera de Suspended no se muestra un motivo anterior. Interpolación de texto, preservación de saltos de línea y corte de palabras largas evitan interpretar HTML o desbordar el detalle; la tabla mantiene su scroll horizontal local. No se recorta ni sustituye el texto recibido.

OD2-111 podrá agregar acciones junto a esta presentación existente, usando el `TournamentDetail` del contenedor. Solo tras una escritura confirmada notificará `updated` para recargar mediante `load()`; no debe duplicar estado/motivo ni calcularlos desde permisos del cliente. Este incremento no implementa ese emisor ni sus acciones. Se conservan ELO, fechas, jugadores Accepted/Eliminated, rondas, navegación y filtros de los incrementos aceptados.

### Verificación frontend aislada y regresión real

`qa/od2-119-suspension/` contiene una entrada de compilación separada con fixtures explícitos y un interceptor terminal que no reenvía ninguna solicitud. Reutiliza rutas, componentes, AuthService e interceptores centrales reales; **los datos y la sesión Jugador de esa entrada son simulados**, sin probar autorización ni persistencia. Un banner identifica siempre esta condición. `src/main.ts`, environments, configuración normal y scripts npm no se alteran; el build productivo no contiene los marcadores del arnés. El servidor de QA se cerró al terminar.

Reproducción opcional desde `frontend/`, sin tocar la API ni bases:

```powershell
npx ng build --configuration development --browser qa/od2-119-suspension/main.ts --ts-config qa/od2-119-suspension/tsconfig.json --index qa/od2-119-suspension/index.html --output-path .angular/od2-119-suspension
node qa/od2-119-suspension/serve.mjs
```

Abrir `http://127.0.0.1:4219/tournaments`. Para simular Jugador, ingresar cualquier email válido y contraseña no vacía en esa entrada únicamente; no usar credenciales reales. Interrumpir el servidor con Ctrl+C. El arnés filtra nombre/estado para estos escenarios; no es una implementación alternativa del contrato de filtros completo ni un modo de producción.

Se comprobaron seis casos en listado y detalle: motivo normal, 200 caracteres con salto de línea/palabra larga/etiqueta HTML literal, motivo ausente, null, respuesta sin campos nuevos y motivo anterior en InProgress oculto. Anónimo y Jugador simulado vieron el mismo contenido; cero nodos img/script creados en el motivo. Fechas ISO, K=0 y jugador Accepted/ELO1216 permanecieron intactos; Eliminated no apareció como aceptado. La evidencia es de presentación frontend, **no integración real de suspensión**. En viewport emulado 390 × 844, documento 375 px; motivo del detalle 351 px y de tabla 192 px, legibles sin overflow global, con scroll local de tabla. No se probó un teléfono físico.

Contra la API real en 5193 y la aplicación normal en 4200 se verificaron como anónimo los cinco torneos visibles, el listado filtrado `name=Detalle&status=InProgress`, detalle QA119DETALLE, sus tres Accepted/ELO1216/1200/1200, fechas y regla Estándar K32, además de regreso conservando ambos filtros. La respuesta no tiene `suspensionReason`; no aparece un motivo inventado. No se modificaron datos ni se ejecutaron migraciones o suites backend. Build productivo (541,51 kB iniciales), build aislado, Prettier y whitespace aprobados. Consola de la aplicación real sin errores/advertencias; el log de fixtures conserva un error de la página `chrome-error://` del primer intento de conexión al servidor aislado, previo a cargar Angular, sin atribuirlo a la aplicación.

| Evidencia revisada | Archivo |
|---|---|
| Fixtures, listado anónimo | [Listado](../docs/evidencias/od2-119/incremento-3b/fixtures-listado-anonimo.jpg) |
| Mismo motivo largo, anónimo y sesión simulada | [Anónimo](../docs/evidencias/od2-119/incremento-3b/fixtures-detalle-largo-anonimo.jpg), [Jugador simulado](../docs/evidencias/od2-119/incremento-3b/fixtures-detalle-largo-autenticado.jpg) |
| Ancho móvil emulado, texto literal completo | [Detalle](../docs/evidencias/od2-119/incremento-3b/fixtures-detalle-largo-movil.jpg), [Tabla desplazada](../docs/evidencias/od2-119/incremento-3b/fixtures-listado-movil.jpg) |
| Regresión de lectura contra API real | [Listado](../docs/evidencias/od2-119/incremento-3b/api-real-listado.jpg), [Detalle](../docs/evidencias/od2-119/incremento-3b/api-real-detalle.jpg) |
| Observaciones DOM, perfiles y límites | [Verificación frontend](../docs/evidencias/od2-119/incremento-3b/verificacion-frontend.json) |

Las siete capturas JPEG finales se abrieron para revisión visual, sin recorte ni reescalado. Se reemplazó una primera captura móvil defectuosa y se restauró el viewport. 3B tiene aceptación interna del coordinador; el nombre JSON propuesto, filtro e integración real de suspensión quedan pendientes de confirmación/verificación. La review formal de Manuel/Rodríguez continúa pendiente. La ausencia de backend no es bloqueo formal de OD2-119.

## OD2-119 — Matriz de cierre para revisión del equipo

Corte: 06/11/2026, implementación revisada b7d6ea5. Se actualizó la referencia remota: develop sigue en 578703a (PR #54), ya ancestro de esta rama; no aparecieron avances nuevos ni se integró nada en este cierre. El diff de PR contiene 50 archivos de frontend, arnés aislado, documentación y evidencia de119, sin src/tests/Datos backend ni migraciones. OD2-102 ya pertenece a la base: su merge se conserva en el historial, pero no vuelve a formar parte del diff entregado como funcionalidad propia.

| Requisito Jira/DoD y PLANS §10 | Evidencia vigente | Estado |
|---|---|---|
| Listado público, columnas y cinco filtros combinables | Incremento1 y cierre: API real con anónimo y tres roles, skill histórica inactiva, rango igual/invertido, limpiar y query params | Verificado contra API real |
| Cancelados ocultos al anónimo, detalle inexistente/id inválido | Recorrido incremento2; 404 anónimo indistinguible e id inválido sin consulta | Verificado; seguridad conservada en servidor |
| Detalle, obligatorias históricas y Accepted/nickname/ELO actual | Incremento2, JSON completo y capturas; Eliminated/rondas/batallas conservados | Verificado contra API real |
| Regla ELO del torneo, incluidos K=0 y K=48 | Incremento3A, cuatro perfiles y comparación de respuestas | Verificado contra API real; backend102 en la base |
| Navegación, cancelación de consultas, carga/vacío/error, reintento, message/details | Cierre1 con proxy temporal y respuesta400 real; incremento2; cambio de id/cancelación en arnés con GET reales | Verificado con los límites de instrumentación documentados; el arnés no acredita Router real |
| Estado/motivo de suspensión públicos, texto largo seguro, ausente/null | Incremento3B, seis fixtures, anónimo/Jugador simulado y móvil | Presentación frontend verificada; no integración real |
| JSON de motivo y filtro Suspended | suspensionReason propuesto por camelCase; API actual devuelve400 al filtro | Confirmación e integración/verificación real pendientes; no bloqueo formal para presentar119 |
| Alojar componentes de otros tickets | Contenedor/presentación separados, TournamentDetail e updated → load documentados; componente de estado compartido | Punto de integración preparado; acciones111/122/123/127 y cuadro129 fuera de este alcance |
| Calidad, móvil, consola, URLs y documentación | Build productivo vigente541,51kB, Prettier/whitespace y capturas; APIs de aplicación normal desde environment; QA fuera de src y sin marcadores en dist | Verificado; móvil emulado, no teléfono físico; URLs loopback solo en arnés explícito de QA |
| PR, CI y review de equipo, merge y Jira | Plantilla frontend contrastada; incrementos aceptados internamente | Publicación no autorizada en este cierre; revisión formal y cierre del DoD global pendientes |

Se reutilizan las verificaciones registradas; no se repiten builds, suites, recorridos o migraciones por este cambio documental. La aplicación no incorpora el arnés al arranque normal ni ofrece acciones de modificación de estado; la confirmación de tales acciones no aplica a este PR de lectura. No se declara completo el DoD global ni una aprobación formal. El uso significativo de Codex y las decisiones aceptadas/descartadas constan en la bitácora.
