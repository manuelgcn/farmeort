import { EloRule } from '../../../shared/models/elo-rule.model';

// Filtros admitidos por el servidor actual; ampliar al integrar el contrato de OD2-109.
export const tournamentFilterStatuses = ['Open', 'InProgress', 'Finished', 'Cancelled'] as const;
export type TournamentFilterStatus = (typeof tournamentFilterStatuses)[number];
// La presentación puede leer Suspendido sin habilitar todavía su consulta como filtro.
export type TournamentStatus = TournamentFilterStatus | 'Suspended';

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
  // Nombre JSON propuesto por camelCase de SuspensionReason; pendiente de confirmar en OD2-109.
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
