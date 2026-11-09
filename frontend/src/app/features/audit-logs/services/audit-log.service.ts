import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { AuditLog, AuditLogFilters } from '../models/audit-log.model';

@Injectable({ providedIn: 'root' })
export class AuditLogService {
  private readonly http = inject(HttpClient);

  getAll(filters: AuditLogFilters): Observable<AuditLog[]> {
    return this.http.get<AuditLog[]>(`${environment.apiUrl}/audit-logs`, {
      params: { ...filters },
    });
  }
}
