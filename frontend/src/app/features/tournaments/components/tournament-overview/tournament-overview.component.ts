import { DatePipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { TournamentDetail } from '../../models/tournament-detail.model';
import { TournamentStatusComponent } from '../tournament-status/tournament-status.component';

@Component({
  selector: 'app-tournament-overview',
  imports: [DatePipe, TournamentStatusComponent],
  templateUrl: './tournament-overview.component.html',
})
export class TournamentOverviewComponent {
  readonly tournament = input.required<TournamentDetail>();
  readonly acceptedPlayers = computed(() =>
    this.tournament().players.filter((player) => player.status === 'Accepted'),
  );
}
