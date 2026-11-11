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

export type UpdateUserRequest = Pick<
  User,
  'name' | 'lastName' | 'email' | 'nickname' | 'birthDate' | 'role'
> & {
  password?: string;
};

export type CreateUserRequest = UpdateUserRequest & { password: string };
