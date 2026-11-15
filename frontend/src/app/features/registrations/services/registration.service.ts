import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Registration, RegistrationEntry, RegistrationFilters } from '../models/registration.model';

@Injectable({ providedIn: 'root' })
export class RegistrationService {
  private readonly http = inject(HttpClient);

  // El alcance lo resuelve la API: Jugador las propias, Organizador sus torneos, Administrador todas.
  getAll(filters: RegistrationFilters = {}): Observable<RegistrationEntry[]> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) {
      if (value !== undefined && value !== '') {
        params = params.set(key, String(value));
      }
    }
    return this.http.get<RegistrationEntry[]>(`${environment.apiUrl}/registrations`, { params });
  }

  register(tournamentId: number): Observable<Registration> {
    return this.http.post<Registration>(this.url(tournamentId), null);
  }

  cancel(tournamentId: number, registrationId: number): Observable<Registration> {
    return this.http.patch<Registration>(`${this.url(tournamentId)}/${registrationId}`, {
      status: 'Cancelled',
    });
  }

  private url(tournamentId: number): string {
    return `${environment.apiUrl}/tournaments/${tournamentId}/registrations`;
  }
}
