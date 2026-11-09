import { Component, DestroyRef, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ErrorService } from '../../../../core/services/error.service';
import { TournamentDetail } from '../../models/tournament-detail.model';
import { TournamentService } from '../../services/tournament.service';

@Component({
  selector: 'app-tournament-cancel',
  templateUrl: './tournament-cancel.component.html',
})
export class TournamentCancelComponent {
  private readonly service = inject(TournamentService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);

  readonly tournament = input.required<TournamentDetail>();
  readonly loading = input(false);
  readonly updated = output<void>();
  protected readonly cancelling = signal(false);

  protected cancel(): void {
    if (this.cancelling() || this.loading()) return;
    const { id, name } = this.tournament();
    if (!confirm(`¿Cancelar el torneo «${name}»?`)) return;

    this.errors.clear();
    this.cancelling.set(true);
    this.service
      .cancel(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.updated.emit();
          this.cancelling.set(false);
        },
        error: () => this.cancelling.set(false),
      });
  }
}
