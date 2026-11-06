import { Component, input } from '@angular/core';
import { TournamentStatus, tournamentStatusNames } from '../../models/tournament.model';

// Lectura compartida por listado/detalle, independiente del rol y de las futuras acciones OD2-111.
@Component({
  selector: 'app-tournament-status',
  templateUrl: './tournament-status.component.html',
  styleUrl: './tournament-status.component.css',
})
export class TournamentStatusComponent {
  readonly status = input.required<TournamentStatus>();
  readonly suspensionReason = input<string | null>();
  protected readonly statusNames = tournamentStatusNames;
}
