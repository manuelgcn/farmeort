import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EloRule } from '../../../../shared/models/elo-rule.model';
import { EloRuleService } from '../../services/elo-rule.service';

@Component({
  selector: 'app-elo-rule-list',
  imports: [RouterLink],
  templateUrl: './elo-rule-list.component.html',
})
export class EloRuleListComponent implements OnInit {
  private readonly ruleService = inject(EloRuleService);

  readonly rules = signal<EloRule[]>([]);
  readonly loading = signal(true);
  readonly failed = signal(false);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.failed.set(false);
    // El rechazo (message y details) lo muestra el interceptor de errores.
    this.ruleService.getAll().subscribe({
      next: (rules) => {
        this.rules.set(rules);
        this.loading.set(false);
      },
      error: () => {
        this.failed.set(true);
        this.loading.set(false);
      },
    });
  }
}
