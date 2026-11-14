import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import {
  BattleDetail,
  BattleFilters,
  BattleSummary,
  CastResult,
  PlayerTurnBattle,
  VerdictResult,
} from '../models/battle.model';

@Injectable({ providedIn: 'root' })
export class BattleService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/battles`;

  getMyTurnBattles(): Observable<PlayerTurnBattle[]> {
    return this.http.get<PlayerTurnBattle[]>(`${environment.apiUrl}/players/me/battles`, {
      params: { myTurn: true },
    });
  }

  getAll(filters: BattleFilters): Observable<BattleSummary[]> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) {
      if (value !== undefined && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return this.http.get<BattleSummary[]>(this.url, { params });
  }

  getById(id: number): Observable<BattleDetail> {
    return this.http.get<BattleDetail>(`${this.url}/${id}`);
  }

  cast(id: number, skillId: number): Observable<CastResult> {
    return this.http.post<CastResult>(`${this.url}/${id}/turns`, { skillId });
  }

  resolve(id: number, winnerId: number, comment: string): Observable<VerdictResult> {
    return this.http.post<VerdictResult>(`${this.url}/${id}/verdict`, { winnerId, comment });
  }
}
