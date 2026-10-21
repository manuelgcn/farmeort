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
