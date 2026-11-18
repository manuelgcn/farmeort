import { Component, DestroyRef, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ErrorService } from '../../../../core/services/error.service';
import { TournamentDetail } from '../../models/tournament-detail.model';
import { TournamentService } from '../../services/tournament.service';

@Component({
  selector: 'app-tournament-generate-round',
  templateUrl: './tournament-generate-round.component.html',
})
export class TournamentGenerateRoundComponent {
  private readonly service = inject(TournamentService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);

  readonly tournament = input.required<TournamentDetail>();
  readonly loading = input(false);
  readonly updated = output<void>();
  protected readonly generating = signal(false);

  protected generate(): void {
    if (this.generating() || this.loading()) return;
    const { id, name } = this.tournament();
    if (!confirm(`¿Generar la siguiente ronda del torneo «${name}»?`)) return;

    this.errors.clear();
    this.generating.set(true);
    this.service
      .generateRound(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.updated.emit();
          this.generating.set(false);
        },
        error: () => this.generating.set(false),
      });
  }
}
