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
  // Un color por estado para distinguirlos de un vistazo; el texto sigue diciendo cuál es.
  protected readonly statusClasses: Record<TournamentStatus, string> = {
    Open: 'bg-success-subtle text-success-emphasis border-success-subtle',
    InProgress: 'bg-primary-subtle text-primary-emphasis border-primary-subtle',
    Suspended: 'bg-warning-subtle text-warning-emphasis border-warning-subtle',
    Finished: 'bg-secondary-subtle text-secondary-emphasis border-secondary-subtle',
    Cancelled: 'bg-danger-subtle text-danger-emphasis border-danger-subtle',
  };
}
