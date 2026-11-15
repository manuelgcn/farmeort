import { EloRule } from '../../../shared/models/elo-rule.model';

// Todos los estados se pueden usar como filtro del listado, incluido Suspendido (OD2-109).
export const tournamentFilterStatuses = [
  'Open',
  'InProgress',
  'Suspended',
  'Finished',
  'Cancelled',
] as const;
export type TournamentFilterStatus = (typeof tournamentFilterStatuses)[number];
export type TournamentStatus = TournamentFilterStatus;

export const tournamentStatusNames: Record<TournamentStatus, string> = {
  Open: 'Abierto',
  InProgress: 'En curso',
  Finished: 'Finalizado',
  Cancelled: 'Cancelado',
  Suspended: 'Suspendido',
};

export interface TournamentSummary {
  id: number;
  code: string;
  name: string;
  description: string;
  status: TournamentStatus;
  // Solo viene mientras el torneo está Suspended (OD2-109); al reanudar desaparece.
  suspensionReason?: string | null;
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
  status?: TournamentFilterStatus;
  from?: string;
  to?: string;
  name?: string;
  mandatorySkillId?: number;
}

export interface TournamentRequest {
  code: string;
  name: string;
  description: string;
  startDate: string;
  endDate: string;
  capacity: number;
  organizerId: number;
  eloRuleId: number;
}
