import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';

const loadTournamentForm = () =>
  import('./components/tournament-form/tournament-form.component').then(
    (m) => m.TournamentFormComponent,
  );

export const tournamentsRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Torneos',
    loadComponent: () =>
      import('./components/tournament-list/tournament-list.component').then(
        (m) => m.TournamentListComponent,
      ),
  },
  {
    path: 'new',
    title: 'Crear torneo',
    canActivate: [roleGuard('Administrator')],
    loadComponent: loadTournamentForm,
  },
  {
    path: ':id/edit',
    title: 'Editar torneo',
    canActivate: [roleGuard('Administrator')],
    loadComponent: loadTournamentForm,
  },
  {
    path: ':id',
    title: 'Detalle del torneo',
    loadComponent: () =>
      import('./components/tournament-detail/tournament-detail.component').then(
        (m) => m.TournamentDetailComponent,
      ),
  },
];
