import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { forkJoin, Subscription } from 'rxjs';
import { AuthService } from '../../../../core/services/auth.service';
import { ErrorService } from '../../../../core/services/error.service';
import { parsePositiveId } from '../../../../shared/utils/positive-id';
import { TournamentDetail } from '../../../tournaments/models/tournament-detail.model';
import { TournamentSummary } from '../../../tournaments/models/tournament.model';
import { TournamentService } from '../../../tournaments/services/tournament.service';
import {
  BattleFilters,
  BattleStatus,
  battleStatuses,
  battleStatusNames,
  BattleSummary,
} from '../../models/battle.model';
import { BattleService } from '../../services/battle.service';

@Component({
  selector: 'app-battle-list',
  imports: [FormsModule, RouterLink],
  templateUrl: './battle-list.component.html',
})
export class BattleListComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly service = inject(BattleService);
  private readonly tournamentService = inject(TournamentService);
  private readonly errors = inject(ErrorService);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private request?: Subscription;

  protected readonly statuses = battleStatuses;
  protected readonly statusNames = battleStatusNames;

  // Formulario: se aplica al pulsar Filtrar, que lo pasa a la URL.
  protected tournamentId = '';
  protected status = '';
  protected round = '';
  protected playerId = '';

  readonly tournaments = signal<TournamentSummary[]>([]);
  readonly tournament = signal<TournamentDetail | null>(null);
  readonly battles = signal<BattleSummary[]>([]);
  readonly applied = signal<BattleFilters>({});
  readonly loading = signal(false);
  readonly failed = signal(false);
  readonly invalidQuery = signal(false);
  readonly loadingTournaments = signal(true);
  readonly tournamentsFailed = signal(false);
  readonly rounds = computed(() => this.tournament()?.rounds.map((round) => round.number) ?? []);

  ngOnInit(): void {
    this.loadTournaments();
    this.route.queryParams
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((params) => this.apply(params));
  }

  loadTournaments(): void {
    // Sin limpiar, un reintento exitoso deja visible el rechazo anterior.
    this.errors.clear();
    this.loadingTournaments.set(true);
    this.tournamentsFailed.set(false);
    this.tournamentService
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tournaments) => {
          const user = this.auth.user();
          // El Organizador solo puede consultar las batallas de sus torneos.
          this.tournaments.set(
            user?.role === 'Organizer'
              ? tournaments.filter((tournament) => tournament.organizerId === user.id)
              : tournaments,
          );
          this.loadingTournaments.set(false);
        },
        error: () => {
          this.tournamentsFailed.set(true);
          this.loadingTournaments.set(false);
        },
      });
  }

  search(): void {
    const tournamentId = parsePositiveId(this.tournamentId);
    if (tournamentId === null) return;
    // Cambiar de torneo descarta la ronda y el jugador del torneo anterior.
    const sameTournament = tournamentId === this.applied().tournamentId;
    this.router.navigate([], {
      queryParams: {
        tournamentId,
        status: this.status || null,
        round: sameTournament ? this.round || null : null,
        playerId: sameTournament ? this.playerId || null : null,
      },
    });
  }

  clearFilters(): void {
    this.router.navigate([], { queryParams: { tournamentId: this.applied().tournamentId } });
  }

  load(): void {
    const filters = this.applied();
    if (filters.tournamentId === undefined) return;
    this.request?.unsubscribe();
    this.errors.clear();
    this.failed.set(false);
    this.loading.set(true);
    this.request = forkJoin({
      battles: this.service.getAll(filters),
      tournament: this.tournamentService.getById(filters.tournamentId),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ battles, tournament }) => {
          this.battles.set(battles);
          this.tournament.set(tournament);
          this.loading.set(false);
        },
        error: () => {
          this.failed.set(true);
          this.loading.set(false);
        },
      });
  }

  nickname(battle: BattleSummary, playerId: number | null): string {
    return battle.participants.find((p) => p.playerId === playerId)?.nickname ?? '—';
  }

  winner(battle: BattleSummary): string {
    return battle.participants.find((p) => p.isWinner)?.nickname ?? '—';
  }

  private apply(params: Params): void {
    const raw = (key: string) => (params[key] as string | undefined) ?? '';
    const tournamentId = parsePositiveId(raw('tournamentId'));
    const round = raw('round') ? parsePositiveId(raw('round')) : undefined;
    const playerId = raw('playerId') ? parsePositiveId(raw('playerId')) : undefined;
    const status = raw('status') as BattleStatus | '';

    this.tournamentId = raw('tournamentId');
    this.status = status;
    this.round = raw('round');
    this.playerId = raw('playerId');
    this.battles.set([]);
    this.failed.set(false);

    const invalid =
      round === null || playerId === null || (status !== '' && !battleStatuses.includes(status));
    this.invalidQuery.set(invalid || (raw('tournamentId') !== '' && tournamentId === null));
    if (this.invalidQuery() || tournamentId === null) {
      this.applied.set({});
      this.tournament.set(null);
      return;
    }

    this.applied.set({
      tournamentId,
      status: status || undefined,
      round: round ?? undefined,
      playerId: playerId ?? undefined,
    });
    this.load();
  }
}
