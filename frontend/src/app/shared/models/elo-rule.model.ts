// Representación de EloRuleResponse, compartida por listado y detalle de torneos.
export interface EloRule {
  id: number;
  name: string;
  kFactor: number;
}

// Body de POST y PUT /elo-rules.
export type EloRuleRequest = Omit<EloRule, 'id'>;
