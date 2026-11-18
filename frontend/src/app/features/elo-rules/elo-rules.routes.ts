import { Routes } from '@angular/router';
import { EloRuleFormComponent } from './components/elo-rule-form/elo-rule-form.component';
import { EloRuleListComponent } from './components/elo-rule-list/elo-rule-list.component';

// Todo el recurso es del Administrador: el guard está en app.routes.ts.
export const eloRulesRoutes: Routes = [
  { path: '', title: 'Reglas de ELO', component: EloRuleListComponent },
  { path: 'new', title: 'Nueva regla de ELO', component: EloRuleFormComponent },
  { path: ':id/edit', title: 'Modificar regla de ELO', component: EloRuleFormComponent },
];
