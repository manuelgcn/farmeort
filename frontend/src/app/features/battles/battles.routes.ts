import { Routes } from '@angular/router';

export const battlesRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Batallas',
    loadComponent: () =>
      import('./components/battle-list/battle-list.component').then((m) => m.BattleListComponent),
  },
  {
    path: ':id',
    title: 'Detalle de la batalla',
    loadComponent: () =>
      import('./components/battle-detail/battle-detail.component').then(
        (m) => m.BattleDetailComponent,
      ),
  },
];
