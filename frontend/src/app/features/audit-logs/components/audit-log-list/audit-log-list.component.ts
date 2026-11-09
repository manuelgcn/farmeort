import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ErrorService } from '../../../../core/services/error.service';
import { parsePositiveId } from '../../../../shared/utils/positive-id';
import { AuditEntityName, AuditLog, AuditLogFilters } from '../../models/audit-log.model';
import { AuditLogService } from '../../services/audit-log.service';

const localMinute = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/;

type SearchResult =
  { kind: 'initial' | 'loading' | 'error' } | { kind: 'ready'; entries: AuditLog[] };

@Component({
  selector: 'app-audit-log-list',
  imports: [FormsModule],
  templateUrl: './audit-log-list.component.html',
})
export class AuditLogListComponent {
  private readonly service = inject(AuditLogService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);

  protected entityName: AuditEntityName | '' = '';
  protected entityId = '';
  protected from = '';
  protected to = '';
  protected readonly validationError = signal('');
  protected readonly result = signal<SearchResult>({ kind: 'initial' });

  protected search(): void {
    if (this.result().kind === 'loading') return;

    const filters = this.readFilters();
    if (typeof filters === 'string') {
      this.validationError.set(filters);
      return;
    }

    this.validationError.set('');
    this.errors.clear();
    this.result.set({ kind: 'loading' });
    this.service
      .getAll(filters)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (entries) => this.result.set({ kind: 'ready', entries }),
        error: () => this.result.set({ kind: 'error' }),
      });
  }

  protected formatOccurredAt(occurredAt: string): string {
    const [date, timeWithOffset] = occurredAt.split('T');
    const [year, month, day] = date.split('-');
    const offset = timeWithOffset.slice(-6);
    // Mostrar la hora y el offset tal como llegaron, sin convertir a la zona del navegador.
    return `${day}/${month}/${year} ${timeWithOffset.slice(0, -6)} (UTC${offset})`;
  }

  private readFilters(): AuditLogFilters | string {
    const { entityName, from, to } = this;
    if (!entityName || !this.entityId || !from || !to) {
      return 'Completá los cuatro filtros para consultar.';
    }
    const entityId = parsePositiveId(this.entityId);
    if (entityId === null) {
      return 'Ingresá un ID entero entre 1 y 2147483647.';
    }
    if (!localMinute.test(from) || !localMinute.test(to)) {
      return 'Ingresá una fecha y hora local válida en ambos campos.';
    }
    if (from >= to) {
      return 'La fecha y hora desde debe ser anterior a la fecha y hora hasta.';
    }
    return { entityName, entityId, from, to };
  }
}
