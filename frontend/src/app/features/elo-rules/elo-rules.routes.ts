import { Routes } from '@angular/router';
import { EloRuleFormComponent } from './components/elo-rule-form/elo-rule-form.component';
import { EloRuleListComponent } from './components/elo-rule-list/elo-rule-list.component';

// Todo el recurso es del Administrador: el guard está en app.routes.ts.
export const eloRulesRoutes: Routes = [
  { path: '', component: EloRuleListComponent },
  { path: 'new', component: EloRuleFormComponent },
  { path: ':id/edit', component: EloRuleFormComponent },
];
