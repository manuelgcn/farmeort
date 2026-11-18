import { Component, computed, input } from '@angular/core';
import { battleStatusNames } from '../../../battles/models/battle.model';
import {
  TournamentBattle,
  TournamentDetail,
  tournamentChampion,
} from '../../models/tournament-detail.model';
import { TournamentStatusComponent } from '../tournament-status/tournament-status.component';

// Público (también el anónimo): dibuja solo el detalle que ya cargó el padre con GET /tournaments/{id}.
@Component({
  selector: 'app-tournament-bracket',
  imports: [TournamentStatusComponent],
  templateUrl: './tournament-bracket.component.html',
  styleUrl: './tournament-bracket.component.css',
})
export class TournamentBracketComponent {
  readonly tournament = input.required<TournamentDetail>();
  protected readonly battleStatusNames = battleStatusNames;

  // log2(cupo) columnas; una ronda sin generar es una columna de casilleros vacíos (null).
  readonly columns = computed(() => {
    const { capacity, rounds } = this.tournament();
    return Array.from({ length: Math.log2(capacity) }, (_, index) => {
      const number = index + 1;
      const battles: (TournamentBattle | null)[] =
        rounds.find((round) => round.number === number)?.battles ??
        Array(capacity / 2 ** number).fill(null);
      return { number, battles };
    });
  });

  readonly champion = computed(() => tournamentChampion(this.tournament()));

  // Un torneo Cancelado ya no va a generar las rondas que le faltaban.
  readonly emptyLabel = computed(() =>
    this.tournament().status === 'Cancelled' ? 'Sin disputar' : 'Por definir',
  );
}
