import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { distinctUntilChanged, map, Subscription, switchMap } from 'rxjs';
import { AuthService } from '../../../../core/services/auth.service';
import { ErrorService } from '../../../../core/services/error.service';
import { parsePositiveId } from '../../../../shared/utils/positive-id';
import { TournamentDetail } from '../../../tournaments/models/tournament-detail.model';
import { TournamentService } from '../../../tournaments/services/tournament.service';
import { BattleDetail, battleStatusNames } from '../../models/battle.model';
import { BattleService } from '../../services/battle.service';
import { BattleCastComponent } from '../battle-cast/battle-cast.component';
import { BattleVerdictComponent } from '../battle-verdict/battle-verdict.component';

@Component({
  selector: 'app-battle-detail',
  imports: [DatePipe, RouterLink, BattleCastComponent, BattleVerdictComponent],
  templateUrl: './battle-detail.component.html',
})
export class BattleDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(BattleService);
  private readonly tournamentService = inject(TournamentService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);
  private request?: Subscription;
  private id: number | null = null;

  protected readonly auth = inject(AuthService);
  protected readonly statusNames = battleStatusNames;

  readonly battle = signal<BattleDetail | null>(null);
  // El torneo aporta su nombre, su estado (Suspendido) y las skills obligatorias para 1.8.
  readonly tournament = signal<TournamentDetail | null>(null);
  readonly mandatorySkillIds = computed(
    () => this.tournament()?.mandatorySkills.map((skill) => skill.id) ?? [],
  );
  // Resultado de la última acción (turno registrado o fallo), visible aunque la acción ya no aplique.
  readonly notice = signal<string | null>(null);
  readonly loading = signal(false);
  readonly invalidId = signal(false);
  readonly errorStatus = signal<number | null>(null);
  readonly listQueryParams = toSignal(this.route.queryParams, { initialValue: {} });

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        map((params) => params.get('id') ?? ''),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((rawId) => {
        this.id = parsePositiveId(rawId);
        this.invalidId.set(this.id === null);
        this.battle.set(null);
        this.tournament.set(null);
        this.notice.set(null);
        this.load();
      });
  }

  load(): void {
    if (this.id === null) return;
    this.request?.unsubscribe();
    // No se vacía la batalla: al recargar tras lanzar o fallar, el resultado de la acción sigue a la vista.
    // Sin limpiar, un reintento o una actualización exitosa deja visible el rechazo anterior.
    this.errors.clear();
    this.errorStatus.set(null);
    this.loading.set(true);
    this.request = this.service
      .getById(this.id)
      .pipe(
        switchMap((battle) => {
          this.battle.set(battle);
          return this.tournamentService.getById(battle.tournamentId);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (tournament) => {
          this.tournament.set(tournament);
          this.loading.set(false);
        },
        error: (error: HttpErrorResponse) => {
          this.errorStatus.set(error.status);
          this.loading.set(false);
        },
      });
  }

  // Tras una acción exitosa se recarga sin borrar el resultado que mostró el hijo.
  reload(notice: string): void {
    this.notice.set(notice);
    this.load();
  }

  nickname(playerId: number | null): string {
    return this.battle()?.participants.find((p) => p.playerId === playerId)?.nickname ?? '—';
  }
}
