import { Routes } from '@angular/router';

export const battlesRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () =>
      import('./components/battle-list/battle-list.component').then((m) => m.BattleListComponent),
  },
  {
    path: ':id',
    loadComponent: () =>
      import('./components/battle-detail/battle-detail.component').then(
        (m) => m.BattleDetailComponent,
      ),
  },
];
