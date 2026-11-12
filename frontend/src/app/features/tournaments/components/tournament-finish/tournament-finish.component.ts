import { Component, DestroyRef, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ErrorService } from '../../../../core/services/error.service';
import { TournamentDetail } from '../../models/tournament-detail.model';
import { TournamentFinishResponse } from '../../models/tournament-finish-response.model';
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
  readonly updated = output<TournamentFinishResponse>();
  readonly activeChange = output<boolean>();
  protected readonly confirming = signal(false);
  protected readonly finishing = signal(false);

  protected confirmFinish(): void {
    if (this.loading() || this.finishing() || this.confirming()) return;
    this.confirming.set(true);
    this.activeChange.emit(true);
  }

  protected cancelConfirmation(): void {
    this.confirming.set(false);
    this.activeChange.emit(false);
  }

  protected finish(): void {
    if (this.loading() || this.finishing() || !this.confirming()) return;
    this.confirming.set(false);
    this.finishing.set(true);
    this.errors.clear();
    this.service
      .finish(this.tournament().id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => {
          this.finishing.set(false);
          this.updated.emit(result);
          this.activeChange.emit(false);
        },
        error: () => {
          this.finishing.set(false);
          this.activeChange.emit(false);
        },
      });
  }
}
