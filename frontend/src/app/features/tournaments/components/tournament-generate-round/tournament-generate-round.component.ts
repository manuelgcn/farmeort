import { Component, DestroyRef, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ErrorService } from '../../../../core/services/error.service';
import { TournamentDetail, TournamentRound } from '../../models/tournament-detail.model';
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
  readonly updated = output<TournamentRound>();
  readonly activeChange = output<boolean>();
  protected readonly generating = signal(false);
  protected readonly confirming = signal(false);

  protected confirmGeneration(): void {
    if (this.generating() || this.loading() || this.confirming()) return;
    this.confirming.set(true);
    this.activeChange.emit(true);
  }

  protected cancelConfirmation(): void {
    this.confirming.set(false);
    this.activeChange.emit(false);
  }

  protected generate(): void {
    if (this.generating() || this.loading() || !this.confirming()) return;
    const { id } = this.tournament();

    this.confirming.set(false);
    this.errors.clear();
    this.generating.set(true);
    this.service
      .generateRound(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (round) => {
          this.generating.set(false);
          this.updated.emit(round);
          this.activeChange.emit(false);
        },
        error: () => {
          this.generating.set(false);
          this.activeChange.emit(false);
        },
      });
  }
}
