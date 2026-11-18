import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { distinctUntilChanged, map, Subscription } from 'rxjs';
import { AuthService } from '../../../../core/services/auth.service';
import { ErrorService } from '../../../../core/services/error.service';
import { parsePositiveId } from '../../../../shared/utils/positive-id';
import { TournamentDetail, tournamentChampion } from '../../models/tournament-detail.model';
import { TournamentService } from '../../services/tournament.service';
import { TournamentBracketComponent } from '../tournament-bracket/tournament-bracket.component';
import { TournamentCancelComponent } from '../tournament-cancel/tournament-cancel.component';
import { TournamentFinishComponent } from '../tournament-finish/tournament-finish.component';
import { TournamentGenerateRoundComponent } from '../tournament-generate-round/tournament-generate-round.component';
import { TournamentMandatorySkillsComponent } from '../tournament-mandatory-skills/tournament-mandatory-skills.component';
import { TournamentOverviewComponent } from '../tournament-overview/tournament-overview.component';
import { TournamentRegistrationComponent } from '../tournament-registration/tournament-registration.component';
import { TournamentResumeComponent } from '../tournament-resume/tournament-resume.component';
import { TournamentSuspendComponent } from '../tournament-suspend/tournament-suspend.component';

@Component({
  selector: 'app-tournament-detail',
  imports: [
    RouterLink,
    TournamentBracketComponent,
    TournamentCancelComponent,
    TournamentFinishComponent,
    TournamentGenerateRoundComponent,
    TournamentMandatorySkillsComponent,
    TournamentOverviewComponent,
    TournamentRegistrationComponent,
    TournamentResumeComponent,
    TournamentSuspendComponent,
  ],
  templateUrl: './tournament-detail.component.html',
})
export class TournamentDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly service = inject(TournamentService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly auth = inject(AuthService);
  private request?: Subscription;
  private id: number | null = null;

  readonly tournament = signal<TournamentDetail | null>(null);
  readonly loading = signal(false);
  readonly invalidId = signal(false);
  readonly errorStatus = signal<number | null>(null);
  readonly champion = computed(() => {
    const tournament = this.tournament();
    return tournament ? tournamentChampion(tournament) : null;
  });
  // Los filtros del listado viajan en la URL del detalle, no solo en history.state.
  readonly listQueryParams = toSignal(
    this.route.queryParamMap.pipe(
      map((params) =>
        Object.fromEntries(
          ['status', 'from', 'to', 'name', 'mandatorySkillId']
            .filter((key) => params.has(key))
            .map((key) => [key, params.get(key)]),
        ),
      ),
    ),
    { initialValue: {} },
  );

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        map((params) => params.get('id') ?? ''),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((rawId) => {
        this.request?.unsubscribe();
        this.id = parsePositiveId(rawId);
        this.invalidId.set(this.id === null);
        this.tournament.set(null);
        this.errorStatus.set(null);
        this.loading.set(false);
        this.errors.clear();
        if (this.id !== null) this.load();
      });
  }

  load(): void {
    if (this.id === null) return;
    this.request?.unsubscribe();
    // No se vacía el detalle: al recargar tras una acción, los hijos siguen montados y no parpadean.
    this.errorStatus.set(null);
    this.errors.clear();
    this.loading.set(true);
    this.request = this.service
      .getById(this.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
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
}
