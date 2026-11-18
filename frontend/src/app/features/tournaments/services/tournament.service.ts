import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Skill } from '../../skills/models/skill.model';
import { TournamentDetail, TournamentRound } from '../models/tournament-detail.model';
import {
  TournamentFilters,
  TournamentRequest,
  TournamentSummary,
} from '../models/tournament.model';

@Injectable({ providedIn: 'root' })
export class TournamentService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/tournaments`;

  getAll(filters: TournamentFilters = {}): Observable<TournamentSummary[]> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) {
      if (value !== undefined && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return this.http.get<TournamentSummary[]>(this.url, { params });
  }

  getById(id: number): Observable<TournamentDetail> {
    return this.http.get<TournamentDetail>(`${this.url}/${id}`);
  }

  generateRound(id: number): Observable<TournamentRound> {
    return this.http.post<TournamentRound>(`${this.url}/${id}/rounds`, null);
  }

  finish(id: number): Observable<unknown> {
    return this.http.patch(`${this.url}/${id}`, { status: 'Finished' });
  }

  // PUT del conjunto completo: reemplaza las obligatorias; [] las quita todas.
  setMandatorySkills(id: number, skillIds: number[]): Observable<Skill[]> {
    return this.http.put<Skill[]>(`${this.url}/${id}/mandatory-skills`, { skillIds });
  }

  create(request: TournamentRequest): Observable<{ id: number }> {
    return this.http.post<{ id: number }>(this.url, request);
  }

  update(id: number, request: TournamentRequest): Observable<{ id: number }> {
    return this.http.put<{ id: number }>(`${this.url}/${id}`, request);
  }

  cancel(id: number): Observable<unknown> {
    return this.http.patch(`${this.url}/${id}`, { status: 'Cancelled' });
  }

  suspend(id: number, reason: string): Observable<unknown> {
    return this.http.patch(`${this.url}/${id}`, { status: 'Suspended', reason });
  }

  resume(id: number): Observable<unknown> {
    return this.http.patch(`${this.url}/${id}`, { status: 'InProgress' });
  }
}
