import { Component, computed, input } from '@angular/core';
import { TournamentDetail } from '../../models/tournament-detail.model';
import { tournamentStatusNames } from '../../models/tournament.model';

@Component({
  selector: 'app-tournament-overview',
  templateUrl: './tournament-overview.component.html',
})
export class TournamentOverviewComponent {
  readonly tournament = input.required<TournamentDetail>();
  readonly acceptedPlayers = computed(() =>
    this.tournament().players.filter((player) => player.status === 'Accepted'),
  );
  protected readonly statusNames = tournamentStatusNames;
}
