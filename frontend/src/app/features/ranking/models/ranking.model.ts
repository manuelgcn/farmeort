export interface RankingEntry {
  position: number;
  nickname: string;
  elo: number;
  battlesWon: number;
  battlesLost: number;
}

export interface RankingFilters {
  top: number;
  tournamentId?: number;
}
