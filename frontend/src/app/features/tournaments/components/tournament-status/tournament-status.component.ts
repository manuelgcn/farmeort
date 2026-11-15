import { Component, input } from '@angular/core';
import { TournamentStatus, tournamentStatusNames } from '../../models/tournament.model';

// Lectura compartida por listado y detalle, igual para todos los roles y el anónimo.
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
