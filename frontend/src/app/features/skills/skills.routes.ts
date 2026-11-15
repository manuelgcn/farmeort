import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';
import { SkillFormComponent } from './components/skill-form/skill-form.component';
import { SkillListComponent } from './components/skill-list/skill-list.component';

export const skillsRoutes: Routes = [
  { path: '', title: 'Catálogo de skills', component: SkillListComponent },
  {
    path: 'new',
    title: 'Nueva skill',
    component: SkillFormComponent,
    canActivate: [roleGuard('Administrator')],
  },
  {
    path: ':id/edit',
    title: 'Modificar skill',
    component: SkillFormComponent,
    canActivate: [roleGuard('Administrator')],
  },
];
