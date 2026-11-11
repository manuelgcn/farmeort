import { Routes } from '@angular/router';
import { UserListComponent } from './components/user-list/user-list.component';

const loadForm = () =>
  import('./components/user-form/user-form.component').then((m) => m.UserFormComponent);

export const usersRoutes: Routes = [
  { path: '', pathMatch: 'full', component: UserListComponent },
  { path: 'new', loadComponent: loadForm },
  { path: ':id/edit', loadComponent: loadForm },
];
