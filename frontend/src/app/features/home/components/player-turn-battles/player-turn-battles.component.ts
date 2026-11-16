import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, map, of, startWith, Subject, switchMap } from 'rxjs';
import { AuthService } from '../../../../core/services/auth.service';
import { ErrorService } from '../../../../core/services/error.service';
import { PlayerTurnBattle } from '../../../battles/models/battle.model';
import { BattleService } from '../../../battles/services/battle.service';

type TurnBattleResult =
  { kind: 'loading' } | { kind: 'error' } | { kind: 'ready'; battles: PlayerTurnBattle[] };

@Component({
  selector: 'app-player-turn-battles',
  imports: [RouterLink],
  templateUrl: './player-turn-battles.component.html',
  styleUrl: './player-turn-battles.component.css',
})
export class PlayerTurnBattlesComponent implements OnInit {
  private readonly service = inject(BattleService);
  private readonly auth = inject(AuthService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refreshes = new Subject<void>();
  private readonly playerSession = toObservable(
    computed(() => (this.auth.user()?.role === 'Player' ? this.auth.token() : null)),
  );

  protected readonly result = signal<TurnBattleResult>({ kind: 'loading' });

  ngOnInit(): void {
    this.playerSession
      .pipe(
        // Un cambio de sesión cancela la lectura anterior y elimina sus resultados.
        switchMap((token) =>
          token
            ? this.refreshes.pipe(
                startWith(undefined),
                switchMap(() => {
                  this.errors.clear();
                  return this.service.getMyTurnBattles().pipe(
                    map((battles): TurnBattleResult => ({ kind: 'ready', battles })),
                    startWith<TurnBattleResult>({ kind: 'loading' }),
                    // El interceptor muestra el motivo y details en la alerta compartida.
                    catchError(() => of<TurnBattleResult>({ kind: 'error' })),
                  );
                }),
              )
            : of<TurnBattleResult>({ kind: 'ready', battles: [] }),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((result) => this.result.set(result));
  }

  protected refresh(): void {
    if (this.result().kind === 'loading') return;
    this.refreshes.next();
  }
}
