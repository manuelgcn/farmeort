import { Routes } from '@angular/router';
import { roleGuard } from '../../core/guards/role.guard';
import { SkillFormComponent } from './components/skill-form/skill-form.component';
import { SkillListComponent } from './components/skill-list/skill-list.component';

export const skillsRoutes: Routes = [
  { path: '', component: SkillListComponent },
  { path: 'new', component: SkillFormComponent, canActivate: [roleGuard('Administrator')] },
  { path: ':id/edit', component: SkillFormComponent, canActivate: [roleGuard('Administrator')] },
];
