import { Routes } from '@angular/router';

export const tournamentsRoutes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./components/tournament-list/tournament-list.component').then(
        (m) => m.TournamentListComponent,
      ),
  },
];
