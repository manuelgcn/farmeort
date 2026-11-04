export interface RegisterPlayerRequest {
  name: string;
  lastName: string;
  email: string;
  nickname: string;
  password: string;
  birthDate: string;
}

export interface Player extends Omit<RegisterPlayerRequest, 'password'> {
  id: number;
  elo: number;
}
