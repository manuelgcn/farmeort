import { Skill } from '../../skills/models/skill.model';

export const battleStatuses = ['Pending', 'InArbitration', 'Finished', 'Cancelled'] as const;
export type BattleStatus = (typeof battleStatuses)[number];

export const battleStatusNames: Record<BattleStatus, string> = {
  Pending: 'Pendiente',
  InArbitration: 'En arbitraje',
  Finished: 'Finalizada',
  Cancelled: 'Cancelada',
};

// Especificación 3.11: eloAfter y eloDelta son null hasta el fallo.
export interface BattleParticipant {
  playerId: number;
  nickname: string;
  playsFirst: boolean;
  isWinner: boolean;
  eloBefore: number;
  eloAfter: number | null;
  eloDelta: number | null;
}

export interface BattleSummary {
  id: number;
  tournamentId: number;
  round: number;
  status: BattleStatus;
  participants: BattleParticipant[];
  currentPlayerId: number | null;
}

// Consulta personal entre torneos (especificación 3.11.1).
export interface PlayerTurnBattle {
  id: number;
  tournamentId: number;
  tournamentName: string;
  round: number;
  opponent: { playerId: number; nickname: string };
}

export interface BattleTurn {
  turnNumber: number;
  playerId: number;
  nickname: string;
  skill: Skill;
  castAt: string;
}

export interface BattleDetail extends BattleSummary {
  turns: BattleTurn[];
  verdictComment: string | null;
  finishedAt: string | null;
}

export interface BattleFilters {
  tournamentId?: number;
  status?: BattleStatus;
  round?: number;
  playerId?: number;
}

// Respuesta de POST /battles/{id}/turns (3.12).
export interface CastResult {
  turnNumber: number;
  playerId: number;
  skillId: number;
  battleStatus: BattleStatus;
  nextPlayerId: number | null;
}

// Respuesta de POST /battles/{id}/verdict (3.13).
export interface VerdictResult {
  id: number;
  status: BattleStatus;
  finishedAt: string;
  verdictComment: string;
  participants: Pick<
    BattleParticipant,
    'playerId' | 'nickname' | 'isWinner' | 'eloBefore' | 'eloAfter'
  >[];
}
