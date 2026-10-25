import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Skill, SkillFilters, SkillRequest } from '../models/skill.model';

@Injectable({ providedIn: 'root' })
export class SkillService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/skills`;

  getAll(filters: SkillFilters = {}): Observable<Skill[]> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) {
      if (value !== undefined && value !== null && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return this.http.get<Skill[]>(this.url, { params });
  }

  getById(id: number): Observable<Skill> {
    return this.http.get<Skill>(`${this.url}/${id}`);
  }

  create(skill: SkillRequest): Observable<Skill> {
    return this.http.post<Skill>(this.url, skill);
  }

  update(id: number, skill: SkillRequest): Observable<Skill> {
    return this.http.put<Skill>(`${this.url}/${id}`, skill);
  }

  setActive(id: number, isActive: boolean): Observable<Skill> {
    return this.http.patch<Skill>(`${this.url}/${id}`, { isActive });
  }
}
