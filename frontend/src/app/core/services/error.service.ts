import { HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { NavigationStart, Router } from '@angular/router';
import { filter } from 'rxjs';
import { ApiError } from '../models/api-error.model';

// Último rechazo de la API; lo muestra el layout y se limpia al navegar.
@Injectable({ providedIn: 'root' })
export class ErrorService {
  readonly current = signal<ApiError | null>(null);

  constructor() {
    inject(Router)
      .events.pipe(filter((event) => event instanceof NavigationStart))
      .subscribe(() => this.clear());
  }

  show(response: HttpErrorResponse): void {
    // Con status 0, `error` es la falla del navegador (p. ej. "Failed to fetch"), no un cuerpo de la API.
    const body: Partial<ApiError> | null =
      response.status !== 0 && typeof response.error === 'object' ? response.error : null;
    this.current.set({
      status: response.status,
      error: body?.error ?? 'Unexpected',
      message: body?.message ?? fallbackMessage(response.status),
      details: body?.details ?? [],
    });
  }

  clear(): void {
    this.current.set(null);
  }
}

// Sin cuerpo de error: la API no respondió (status 0, CORS o caída) o la ruta no existe (404/405).
function fallbackMessage(status: number): string {
  return status === 0
    ? 'No se pudo conectar con la API.'
    : `La API respondió con un error inesperado (HTTP ${status}).`;
}
