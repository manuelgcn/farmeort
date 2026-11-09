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
    loadComponent: () =>
      import('./components/tournament-list/tournament-list.component').then(
        (m) => m.TournamentListComponent,
      ),
  },
  {
    path: 'new',
    canActivate: [roleGuard('Administrator')],
    loadComponent: loadTournamentForm,
  },
  {
    path: ':id/edit',
    canActivate: [roleGuard('Administrator')],
    loadComponent: loadTournamentForm,
  },
  {
    path: ':id',
    loadComponent: () =>
      import('./components/tournament-detail/tournament-detail.component').then(
        (m) => m.TournamentDetailComponent,
      ),
  },
];
