export const registrationStatuses = ['Accepted', 'Cancelled', 'Eliminated'] as const;
export type RegistrationStatus = (typeof registrationStatuses)[number];

export const registrationStatusNames: Record<RegistrationStatus, string> = {
  Accepted: 'Aceptada',
  Cancelled: 'Cancelada',
  Eliminated: 'Eliminada',
};

// Respuesta de POST y PATCH /tournaments/{id}/registrations.
export interface Registration {
  id: number;
  playerId: number;
  nickname: string;
  status: RegistrationStatus;
}

// Fila de GET /registrations (1.6); registeredAt viene en UTC.
export interface RegistrationEntry extends Registration {
  tournamentId: number;
  tournamentCode: string;
  elo: number;
  registeredAt: string;
}

export interface RegistrationFilters {
  tournamentId?: number;
  status?: RegistrationStatus;
  from?: string;
  to?: string;
}
