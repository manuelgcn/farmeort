import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { EloRule, EloRuleRequest } from '../../../shared/models/elo-rule.model';

@Injectable({ providedIn: 'root' })
export class EloRuleService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/elo-rules`;

  getAll(): Observable<EloRule[]> {
    return this.http.get<EloRule[]>(this.url);
  }

  getById(id: number): Observable<EloRule> {
    return this.http.get<EloRule>(`${this.url}/${id}`);
  }

  create(rule: EloRuleRequest): Observable<EloRule> {
    return this.http.post<EloRule>(this.url, rule);
  }

  update(id: number, rule: EloRuleRequest): Observable<EloRule> {
    return this.http.put<EloRule>(`${this.url}/${id}`, rule);
  }
}
