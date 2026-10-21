export type Role = 'Player' | 'Organizer' | 'Administrator';

export const roleNames: Record<Role, string> = {
  Player: 'Jugador',
  Organizer: 'Organizador',
  Administrator: 'Administrador',
};

export interface SessionUser {
  id: number;
  nickname: string;
  role: Role;
}

// Respuesta de POST /sessions.
export interface Session {
  token: string;
  user: SessionUser;
}
