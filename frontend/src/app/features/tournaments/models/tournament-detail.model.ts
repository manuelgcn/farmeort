import { Skill } from '../../skills/models/skill.model';
import { TournamentSummary } from './tournament.model';

// GET del torneo excluye inscripciones Cancelled, pero conserva las Eliminated.
export interface TournamentPlayer {
  id: number;
  nickname: string;
  elo: number;
  status: 'Accepted' | 'Eliminated';
}

export interface TournamentBattleParticipant {
  registrationId: number;
  playerId: number;
  nickname: string;
  eloBefore: number;
  playsFirst: boolean;
}

export interface TournamentBattle {
  id: number;
  status: 'Pending' | 'InArbitration' | 'Finished' | 'Cancelled';
  participants: TournamentBattleParticipant[];
  winnerId: number | null;
}

export interface TournamentRound {
  id: number;
  number: number;
  battles: TournamentBattle[];
}

export interface TournamentDetail extends TournamentSummary {
  mandatorySkills: Skill[];
  players: TournamentPlayer[];
  rounds: TournamentRound[];
}

// El detalle no trae el campeón: al finalizar es la única inscripción que sigue Accepted (Tournament.Finish).
export function tournamentChampion(detail: TournamentDetail): TournamentPlayer | null {
  if (detail.status !== 'Finished') return null;
  return detail.players.find((player) => player.status === 'Accepted') ?? null;
}
