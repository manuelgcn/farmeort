import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { SkillImporter, SkillImportResult } from '../models/skill-importer.model';

@Injectable({ providedIn: 'root' })
export class SkillImporterService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/skill-importers`;

  // Sin caché: un plugin copiado con la API corriendo aparece en el pedido siguiente.
  getAll(): Observable<SkillImporter[]> {
    return this.http.get<SkillImporter[]>(this.url);
  }

  import(name: string, args: Record<string, string>): Observable<SkillImportResult> {
    // El nombre lo define el plugin: se codifica para que no rompa la ruta.
    return this.http.post<SkillImportResult>(`${this.url}/${encodeURIComponent(name)}/imports`, {
      arguments: args,
    });
  }
}
