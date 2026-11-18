import { Routes } from '@angular/router';
import { anonymousGuard, roleGuard } from './core/guards/role.guard';
import { MainLayoutComponent } from './layouts/main-layout/main-layout.component';

// Una línea lazy por pantalla o funcionalidad, con su guard de rol (receta en frontend/README.md).
export const routes: Routes = [
  {
    path: '',
    component: MainLayoutComponent,
    children: [
      {
        path: '',
        pathMatch: 'full',
        title: 'Inicio',
        loadComponent: () =>
          import('./features/home/components/home/home.component').then((m) => m.HomeComponent),
      },
      {
        path: 'login',
        title: 'Ingresar',
        canActivate: [anonymousGuard],
        loadComponent: () =>
          import('./features/auth/components/login/login.component').then((m) => m.LoginComponent),
      },
      {
        path: 'register',
        title: 'Registro de jugador',
        canActivate: [anonymousGuard],
        loadComponent: () =>
          import('./features/auth/components/register/register.component').then(
            (m) => m.RegisterComponent,
          ),
      },
      {
        path: 'tournaments',
        loadChildren: () =>
          import('./features/tournaments/tournaments.routes').then((m) => m.tournamentsRoutes),
      },
      {
        path: 'skills',
        loadChildren: () => import('./features/skills/skills.routes').then((m) => m.skillsRoutes),
      },
      {
        path: 'registrations',
        title: 'Inscripciones',
        canActivate: [roleGuard('Player', 'Organizer', 'Administrator')],
        loadComponent: () =>
          import('./features/registrations/components/registration-list/registration-list.component').then(
            (m) => m.RegistrationListComponent,
          ),
      },
      {
        path: 'battles',
        canActivate: [roleGuard('Player', 'Organizer', 'Administrator')],
        canActivateChild: [roleGuard('Player', 'Organizer', 'Administrator')],
        loadChildren: () =>
          import('./features/battles/battles.routes').then((m) => m.battlesRoutes),
      },
      {
        path: 'my-skills',
        title: 'Mis skills',
        canActivate: [roleGuard('Player')],
        loadComponent: () =>
          import('./features/my-skills/components/my-skill-list/my-skill-list.component').then(
            (m) => m.MySkillListComponent,
          ),
      },
      {
        path: 'ranking',
        title: 'Ranking de jugadores',
        loadComponent: () =>
          import('./features/ranking/components/ranking-list/ranking-list.component').then(
            (m) => m.RankingListComponent,
          ),
      },
      {
        path: 'elo-rules',
        canActivate: [roleGuard('Administrator')],
        loadChildren: () =>
          import('./features/elo-rules/elo-rules.routes').then((m) => m.eloRulesRoutes),
      },
      {
        path: 'skill-imports',
        title: 'Importar skills',
        canActivate: [roleGuard('Administrator')],
        loadComponent: () =>
          import('./features/skill-imports/components/skill-import/skill-import.component').then(
            (m) => m.SkillImportComponent,
          ),
      },
      {
        path: 'audit-logs',
        title: 'Auditoría',
        canActivate: [roleGuard('Administrator')],
        loadComponent: () =>
          import('./features/audit-logs/components/audit-log-list/audit-log-list.component').then(
            (m) => m.AuditLogListComponent,
          ),
      },
      {
        path: 'users',
        canActivate: [roleGuard('Administrator')],
        // Revalida la sesión y el rol también al navegar entre pantallas hijas de Usuarios.
        canActivateChild: [roleGuard('Administrator')],
        loadChildren: () => import('./features/users/users.routes').then((m) => m.usersRoutes),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
