import { EloRule } from '../../../shared/models/elo-rule.model';

// Respuesta del PATCH Finished; el GET de detalle no incluye champion.
export interface TournamentFinishResponse {
  id: number;
  code: string;
  name: string;
  description: string;
  startDate: string;
  endDate: string;
  capacity: number;
  organizerId: number;
  status: 'Finished';
  eloRule: EloRule;
  champion: { id: number; nickname: string };
}
