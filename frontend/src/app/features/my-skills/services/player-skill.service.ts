import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PlayerSkill } from '../models/player-skill.model';

@Injectable({ providedIn: 'root' })
export class PlayerSkillService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/players/me/skills`;

  getAll(): Observable<PlayerSkill[]> {
    return this.http.get<PlayerSkill[]>(this.url);
  }

  add(declaration: PlayerSkill): Observable<PlayerSkill> {
    return this.http.post<PlayerSkill>(this.url, declaration);
  }

  remove(skillId: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${skillId}`);
  }
}
