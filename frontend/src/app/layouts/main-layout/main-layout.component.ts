import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Role, roleNames } from '../../core/models/session.model';
import { AuthService } from '../../core/services/auth.service';
import { ErrorService } from '../../core/services/error.service';
import { ErrorAlertComponent } from '../../shared/components/error-alert/error-alert.component';

interface MenuItem {
  label: string;
  path: string;
  roles?: Role[]; // Sin roles: lo ve cualquiera, también el anónimo.
}

interface MenuGroup {
  label: string;
  items: MenuItem[];
}

const signedIn: Role[] = ['Player', 'Organizer', 'Administrator'];

// Un ítem por pantalla, agrupado por tema; cada ticket del front completa el suyo.
const menuGroups: MenuGroup[] = [
  {
    label: 'Competencia',
    items: [
      { label: 'Torneos', path: '/tournaments' },
      { label: 'Inscripciones', path: '/registrations', roles: signedIn },
      { label: 'Batallas', path: '/battles', roles: signedIn },
      { label: 'Ranking', path: '/ranking' },
    ],
  },
  {
    label: 'Skills',
    items: [
      { label: 'Catálogo', path: '/skills' },
      { label: 'Mis skills', path: '/my-skills', roles: ['Player'] },
      { label: 'Importar skills', path: '/skill-imports', roles: ['Administrator'] },
    ],
  },
  {
    label: 'Administración',
    items: [
      { label: 'Usuarios', path: '/users', roles: ['Administrator'] },
      { label: 'Reglas de ELO', path: '/elo-rules', roles: ['Administrator'] },
      { label: 'Auditoría', path: '/audit-logs', roles: ['Administrator'] },
    ],
  },
];

@Component({
  selector: 'app-main-layout',
  imports: [RouterLink, RouterLinkActive, RouterOutlet, ErrorAlertComponent],
  templateUrl: './main-layout.component.html',
  styleUrl: './main-layout.component.css',
})
export class MainLayoutComponent {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  protected readonly errors = inject(ErrorService);
  protected readonly roleNames = roleNames;

  // Sin el JS de Bootstrap: el menú del celular se abre y cierra con esta señal.
  protected readonly menuOpen = signal(false);

  protected readonly groups = computed(() => {
    const role = this.auth.user()?.role;
    return menuGroups
      .map((group) => ({
        ...group,
        items: group.items.filter((item) => !item.roles || (role && item.roles.includes(role))),
      }))
      .filter((group) => group.items.length > 0);
  });

  // Escape cierra el menú del celular y devuelve el foco al botón que lo abrió.
  protected closeMenu(toggle: HTMLElement): void {
    if (!this.menuOpen()) return;
    this.menuOpen.set(false);
    toggle.focus();
  }

  // Un segundo DELETE con el token ya revocado daría un 401 falso.
  protected readonly loggingOut = signal(false);

  logout(): void {
    this.loggingOut.set(true);
    this.menuOpen.set(false);
    this.auth.logout().subscribe({
      next: () => {
        this.loggingOut.set(false);
        this.router.navigateByUrl('/');
      },
      // El interceptor ya mostró el rechazo y, si fue un 401, mandó al login.
      error: () => this.loggingOut.set(false),
    });
  }
}
