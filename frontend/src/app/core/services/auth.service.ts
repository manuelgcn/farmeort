import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Session } from '../models/session.model';

// sessionStorage (D8): la sesión se pierde al cerrar la pestaña.
const sessionKey = 'session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = signal<Session | null>(readStoredSession());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.token ?? null);

  login(email: string, password: string): Observable<Session> {
    return this.http.post<Session>(`${environment.apiUrl}/sessions`, { email, password }).pipe(
      tap((session) => {
        sessionStorage.setItem(sessionKey, JSON.stringify(session));
        this.session.set(session);
      }),
    );
  }

  // Limpia solo si la API confirmó la revocación: el token no vence, y si falla hay que poder
  // reintentar. Un 401 (sesión ya inválida) lo limpia el interceptor de errores.
  logout(): Observable<void> {
    return this.http.delete<void>(`${environment.apiUrl}/sessions`).pipe(tap(() => this.clear()));
  }

  clear(): void {
    sessionStorage.removeItem(sessionKey);
    this.session.set(null);
  }
}

function readStoredSession(): Session | null {
  try {
    return JSON.parse(sessionStorage.getItem(sessionKey) ?? 'null');
  } catch {
    return null;
  }
}
