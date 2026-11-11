import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule, NgForm } from '@angular/forms';
import { catchError, map, of, startWith, Subject, switchMap } from 'rxjs';
import { ErrorService } from '../../../../core/services/error.service';
import { TournamentSummary } from '../../../tournaments/models/tournament.model';
import { TournamentService } from '../../../tournaments/services/tournament.service';
import { RankingEntry, RankingFilters } from '../../models/ranking.model';
import { RankingService } from '../../services/ranking.service';

type RankingResult =
  { kind: 'loading' } | { kind: 'error' } | { kind: 'ready'; entries: RankingEntry[] };

@Component({
  selector: 'app-ranking-list',
  imports: [FormsModule],
  templateUrl: './ranking-list.component.html',
})
export class RankingListComponent implements OnInit {
  private readonly service = inject(RankingService);
  private readonly catalogue = inject(TournamentService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly searches = new Subject<RankingFilters>();
  private appliedFilters: RankingFilters = { top: 10 };
  private rankingFailure: HttpErrorResponse | null = null;

  protected readonly maximumTop = 2147483647;
  protected readonly tournaments = signal<TournamentSummary[]>([]);
  protected readonly tournamentsLoading = signal(false);
  protected readonly tournamentsFailed = signal(false);
  protected readonly result = signal<RankingResult>({ kind: 'loading' });
  protected draft = { top: 10 as number | null, tournamentId: null as number | null };

  ngOnInit(): void {
    this.searches
      .pipe(
        switchMap((filters) => {
          this.rankingFailure = null;
          this.errors.clear();
          return this.service.getAll(filters).pipe(
            map((entries): RankingResult => ({ kind: 'ready', entries })),
            startWith<RankingResult>({ kind: 'loading' }),
            catchError((error: HttpErrorResponse) => {
              this.rankingFailure = error;
              return of<RankingResult>({ kind: 'error' });
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => this.result.set(result));
    this.search();
    this.loadTournaments();
  }

  protected validTop(): boolean {
    const top = this.draft.top;
    return top !== null && Number.isInteger(top) && top >= 1 && top <= this.maximumTop;
  }

  protected search(form?: NgForm): void {
    if (form?.invalid || !this.validTop()) {
      form?.control.markAllAsTouched();
      return;
    }
    const top = this.draft.top;
    if (top === null) return;
    this.appliedFilters = {
      top,
      ...(this.draft.tournamentId === null ? {} : { tournamentId: this.draft.tournamentId }),
    };
    this.retry();
  }

  protected clearFilters(form: NgForm): void {
    this.draft = { top: 10, tournamentId: null };
    form.resetForm(this.draft);
    this.search();
  }

  protected retry(): void {
    this.searches.next({ ...this.appliedFilters });
  }

  protected loadTournaments(): void {
    if (this.tournamentsLoading()) return;
    this.tournamentsLoading.set(true);
    this.tournamentsFailed.set(false);
    // El catálogo es independiente: reintentarlo no limpia un rechazo del ranking.
    this.catalogue
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tournaments) => {
          this.tournaments.set(tournaments);
          this.tournamentsLoading.set(false);
          this.restoreRankingError();
        },
        error: () => {
          this.tournamentsFailed.set(true);
          this.tournamentsLoading.set(false);
          this.restoreRankingError();
        },
      });
  }

  private restoreRankingError(): void {
    if (this.rankingFailure) this.errors.show(this.rankingFailure);
  }
}
