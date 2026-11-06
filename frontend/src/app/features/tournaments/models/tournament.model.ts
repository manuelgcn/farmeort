import { EloRule } from '../../../shared/models/elo-rule.model';

export const tournamentStatuses = ['Open', 'InProgress', 'Finished', 'Cancelled'] as const;
export type TournamentStatus = (typeof tournamentStatuses)[number];

export const tournamentStatusNames: Record<TournamentStatus, string> = {
  Open: 'Abierto',
  InProgress: 'En curso',
  Finished: 'Finalizado',
  Cancelled: 'Cancelado',
};

export interface TournamentSummary {
  id: number;
  code: string;
  name: string;
  description: string;
  status: TournamentStatus;
  // DateOnly de la API: se conservan como fechas ISO de calendario, sin convertir a Date.
  startDate: string;
  endDate: string;
  capacity: number;
  acceptedRegistrations: number;
  organizerId: number;
  organizerName: string;
  eloRule: EloRule;
}

export interface TournamentFilters {
  status?: TournamentStatus;
  from?: string;
  to?: string;
  name?: string;
  mandatorySkillId?: number;
}
