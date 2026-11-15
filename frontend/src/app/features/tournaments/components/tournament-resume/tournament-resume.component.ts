import { Component, DestroyRef, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ErrorService } from '../../../../core/services/error.service';
import { TournamentDetail } from '../../models/tournament-detail.model';
import { TournamentService } from '../../services/tournament.service';

@Component({
  selector: 'app-tournament-resume',
  templateUrl: './tournament-resume.component.html',
})
export class TournamentResumeComponent {
  private readonly service = inject(TournamentService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);

  readonly tournament = input.required<TournamentDetail>();
  readonly loading = input(false);
  readonly updated = output<void>();
  protected readonly resuming = signal(false);

  protected resume(): void {
    if (this.resuming() || this.loading()) return;
    const { id, name } = this.tournament();
    if (!confirm(`¿Reanudar el torneo «${name}»?`)) return;

    this.errors.clear();
    this.resuming.set(true);
    this.service
      .resume(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.updated.emit();
          this.resuming.set(false);
        },
        error: () => this.resuming.set(false),
      });
  }
}
