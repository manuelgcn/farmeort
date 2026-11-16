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
  { path: '', title: 'Catálogo de skills', component: SkillListComponent },
  { path: 'new', title: 'Nueva skill', component: SkillFormComponent, canActivate: [roleGuard('Administrator')] },
];
```

y `app.routes.ts` suma **una sola línea** lazy dentro de `children` del layout:

```ts
{ path: 'skills', loadChildren: () => import('./features/skills/skills.routes').then((m) => m.skillsRoutes) },
```

`roleGuard()` sin argumentos exige solo sesión; `roleGuard('Player', 'Organizer')` exige uno de esos roles. Sin sesión manda al login; con otro rol, al inicio. Si la funcionalidad tiene una sola pantalla, alcanza con `loadComponent` (como `login` en `app.routes.ts`). Cada ruta lleva `title`, el mismo texto que el `<h1>`: `PageTitleStrategy` lo muestra en la pestaña como «Catálogo de skills | FarmeORT».

**5. Menú.** El ítem ya está en `menuGroups` de `layouts/main-layout/main-layout.component.ts`, dentro de su grupo y con sus roles; si cambia la ruta o los roles, se ajusta esa línea.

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

## Consulta pública de torneos (OD2-119)

Con la API y el frontend levantados según los pasos anteriores, abrí `http://localhost:4200/tournaments`. El listado conserva los filtros en la URL al recargar o volver desde el detalle.

- La SPA consulta `GET /api/v1/tournaments` con `name`, `status`, `from`, `to` y `mandatorySkillId`, y `GET /api/v1/tournaments/{id}` para el detalle. Las fechas usan `AAAA-MM-DD`. El interceptor agrega `Authorization` con el token de sesión cuando corresponde. La API oculta los torneos cancelados al visitante anónimo.
- El filtro admite `Open`, `InProgress`, `Finished` y `Cancelled`. Listado y detalle reciben `eloRule` con `id`, `name` y `kFactor`, incluido cero. El detalle también presenta las skills obligatorias históricas y el ELO actual de los jugadores con inscripción `Accepted`. El contrato HTTP está en la [especificación de la API](../docs/especificacion-api.md).
- La vista puede representar `Suspended` y un motivo opcional `suspensionReason`, cuyo nombre JSON queda por confirmar con OD2-109. La API actual devuelve 400 para `status=Suspended`. El selector y la validación de la URL siguen el contrato vigente.

## Alta y edición de torneos (OD2-121)

Como Administrador, entrá al listado para crear un torneo o al detalle de un torneo Abierto para editarlo. El formulario consulta `GET /elo-rules` y ofrece las reglas en un selector con su nombre y su K (OD2-103). El alta arranca sin regla elegida, porque `eloRuleId` es obligatorio y la API no asigna Estándar por defecto (D2); la edición preselecciona la regla del detalle. Si falla la consulta, el formulario queda bloqueado y la alerta muestra el motivo.

## Reglas de ELO (OD2-103)

Como Administrador, entrá a **Reglas de ELO** en el menú (`/elo-rules`). El listado muestra nombre y factor K de cada regla, y permite crear una o editarla. El formulario valida nombre de 3 a 30 caracteres y K entero de 0 a 64; la API sigue siendo la fuente de verdad, y sus rechazos (409 `EloRuleNameAlreadyExists`, 400 `Validation`) se ven en la alerta con `message` y `details`. Las rutas tienen `roleGuard('Administrator')`. Cambiar el K no recalcula batallas ya falladas.

La edición de un torneo Abierto acepta una fecha de inicio anterior a hoy: la regla «inicio no anterior a hoy» es solo del alta (letra 2.3), y el formulario ya la aplicaba solo al crear. El backend se alineó con esa lectura desde la corrección del 2026-11-10: el PUT con la fecha pasada responde 200 y conserva el cambio.

Como Administrador, podés cancelar desde el detalle de un torneo Abierto, En curso o Suspendido. Al confirmar, la pantalla envía `PATCH /tournaments/<id>` con `{"status":"Cancelled"}` y recarga el detalle. La vuelta al listado conserva los filtros de la URL.

La cancelación desde Suspendido queda pendiente de verificación con OD2-109. La API de `2a7f987` devuelve `400 Validation` al intentar suspender un torneo En curso. Para repetir el recorrido cuando esté disponible esa API, suspendé un torneo En curso como Organizador dueño mediante `PATCH /tournaments/<id>` con `status: "Suspended"` y un motivo válido. Luego ingresá como Administrador, abrí el detalle, confirmá **Cancelar torneo** y verificá por GET que el estado pasó a `Cancelled`.

## Importar skills (OD2-107)

Como Administrador, entrá a **Skills → Importar** en el menú (`/skill-imports`, con `roleGuard('Administrator')`). La pantalla no conoce ningún importador: arma las pestañas con `GET /skill-importers` y, para el elegido, un campo por cada parámetro que declara (etiqueta, obligatorio u opcional). Al importar envía `POST /skill-importers/{name}/imports` solo con los argumentos declarados, sin los opcionales vacíos, y muestra cuántas skills entraron y la tabla de rechazadas con su posición, código y motivo, también cuando se rechazaron todas. Un 400 (`SkillImportSourceUnreadable`, falta un argumento) o un 404 se ven en la alerta con `message` y `details`.

**Actualizar importadores** repite el `GET`, sin caché: un plugin copiado a `Plugins/` con la API corriendo aparece sin tocar el front ni reiniciar. Hoy los plugins solo declaran parámetros `Text`; cualquier otro tipo se muestra como texto.

Para probarlo, compilá antes la solución en la misma configuración que la API (`dotnet run` solo no copia las dll a `Plugins/`) e importá `Datos/importacion/skills.json` con el importador JSON, pasando su ruta absoluta en el servidor.
