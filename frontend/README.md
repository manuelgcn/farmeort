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

El menú **Torneos** abre `/tournaments`, sin guard de autenticación o rol. La ruta lazy carga un componente standalone con FormsModule, signals y Bootstrap. `features/tournaments/models/tournament.model.ts` tipa el resumen y los filtros; `services/tournament.service.ts` consulta `GET /tournaments` usando `environment.apiUrl` y los interceptores existentes.

La tabla conserva código, nombre, descripción, fechas ISO de calendario, cupo, cantidad de inscripciones aceptadas y nombre del organizador tal como llegan de la API. Los estados actuales se muestran como Abierto, En curso, Finalizado y Cancelado. La API decide la visibilidad: no se filtran Cancelados por seguridad en el cliente. No hay enlaces al detalle, que corresponde al siguiente incremento, ni estados de suspensión o campos ELO anticipados.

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
