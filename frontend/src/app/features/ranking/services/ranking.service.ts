import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { RankingEntry, RankingFilters } from '../models/ranking.model';

@Injectable({ providedIn: 'root' })
export class RankingService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/ranking`;

  getAll({ top, tournamentId }: RankingFilters): Observable<RankingEntry[]> {
    let params = new HttpParams().set('top', top);
    if (tournamentId !== undefined) params = params.set('tournamentId', tournamentId);
    return this.http.get<RankingEntry[]>(this.url, { params });
  }
}
