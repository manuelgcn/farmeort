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

// Un ítem por pantalla; cada ticket del front completa el suyo.
const menuItems: MenuItem[] = [
  { label: 'Torneos', path: '/tournaments' },
  { label: 'Ranking', path: '/ranking' },
  { label: 'Skills', path: '/skills' },
  { label: 'Mis skills', path: '/my-skills', roles: ['Player'] },
  {
    label: 'Inscripciones',
    path: '/registrations',
    roles: ['Player', 'Organizer', 'Administrator'],
  },
  { label: 'Batallas', path: '/battles', roles: ['Player', 'Organizer', 'Administrator'] },
  { label: 'Usuarios', path: '/users', roles: ['Administrator'] },
  { label: 'Reglas de ELO', path: '/elo-rules', roles: ['Administrator'] },
  { label: 'Importar skills', path: '/skill-imports', roles: ['Administrator'] },
  { label: 'Auditoría', path: '/audit-logs', roles: ['Administrator'] },
];

@Component({
  selector: 'app-main-layout',
  imports: [RouterLink, RouterLinkActive, RouterOutlet, ErrorAlertComponent],
  templateUrl: './main-layout.component.html',
})
export class MainLayoutComponent {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  protected readonly errors = inject(ErrorService);
  protected readonly roleNames = roleNames;

  protected readonly items = computed(() => {
    const role = this.auth.user()?.role;
    return menuItems.filter((item) => !item.roles || (role && item.roles.includes(role)));
  });

  // Un segundo DELETE con el token ya revocado daría un 401 falso.
  protected readonly loggingOut = signal(false);

  logout(): void {
    this.loggingOut.set(true);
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
