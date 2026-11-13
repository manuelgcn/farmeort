import { Component, DestroyRef, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ErrorService } from '../../../../core/services/error.service';
import { TournamentDetail } from '../../models/tournament-detail.model';
import { TournamentService } from '../../services/tournament.service';

@Component({
  selector: 'app-tournament-finish',
  templateUrl: './tournament-finish.component.html',
})
export class TournamentFinishComponent {
  private readonly service = inject(TournamentService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);

  readonly tournament = input.required<TournamentDetail>();
  readonly loading = input(false);
  readonly updated = output<void>();
  protected readonly finishing = signal(false);

  protected finish(): void {
    if (this.finishing() || this.loading()) return;
    const { id, name } = this.tournament();
    if (!confirm(`¿Finalizar el torneo «${name}»?`)) return;

    this.errors.clear();
    this.finishing.set(true);
    this.service
      .finish(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.updated.emit();
          this.finishing.set(false);
        },
        error: () => this.finishing.set(false),
      });
  }
}
