import { Role } from '../../../core/models/session.model';

export interface User {
  id: number;
  name: string;
  lastName: string;
  email: string;
  nickname: string;
  birthDate: string;
  role: Role;
  elo: number;
}

export interface UserFilters {
  name?: string;
  lastName?: string;
  nickname?: string;
}
