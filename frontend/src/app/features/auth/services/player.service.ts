import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Player, RegisterPlayerRequest } from '../models/player.model';

@Injectable({ providedIn: 'root' })
export class PlayerService {
  private readonly http = inject(HttpClient);

  register(player: RegisterPlayerRequest): Observable<Player> {
    return this.http.post<Player>(`${environment.apiUrl}/players`, player);
  }
}
