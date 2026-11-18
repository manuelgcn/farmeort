import { Component, computed, DestroyRef, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ErrorService } from '../../../../core/services/error.service';
import { TournamentDetail } from '../../models/tournament-detail.model';
import { TournamentService } from '../../services/tournament.service';

@Component({
  selector: 'app-tournament-suspend',
  templateUrl: './tournament-suspend.component.html',
})
export class TournamentSuspendComponent {
  private readonly service = inject(TournamentService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);

  readonly tournament = input.required<TournamentDetail>();
  readonly loading = input(false);
  readonly updated = output<void>();

  // Mismos límites que la API, que recorta el motivo antes de medirlo.
  protected readonly minLength = 10;
  protected readonly maxLength = 200;
  protected readonly reason = signal('');
  protected readonly length = computed(() => this.reason().trim().length);
  protected readonly valid = computed(
    () => this.length() >= this.minLength && this.length() <= this.maxLength,
  );
  protected readonly suspending = signal(false);

  protected suspend(): void {
    if (this.suspending() || this.loading() || !this.valid()) return;
    const { id, name } = this.tournament();
    if (!confirm(`¿Suspender el torneo «${name}»?`)) return;

    this.errors.clear();
    this.suspending.set(true);
    this.service
      .suspend(id, this.reason().trim())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.updated.emit();
          this.suspending.set(false);
        },
        error: () => this.suspending.set(false),
      });
  }
}
