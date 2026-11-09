import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { EloRule } from '../../../shared/models/elo-rule.model';

@Injectable({ providedIn: 'root' })
export class EloRuleService {
  private readonly http = inject(HttpClient);

  getById(id: number): Observable<EloRule> {
    return this.http.get<EloRule>(`${environment.apiUrl}/elo-rules/${id}`);
  }
}
