import { Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { parsePositiveId } from '../../../../shared/utils/positive-id';

const localMinute = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/;

@Component({
  selector: 'app-audit-log-list',
  imports: [FormsModule],
  templateUrl: './audit-log-list.component.html',
})
export class AuditLogListComponent {
  protected entityName: 'Skill' | 'Tournament' | '' = '';
  protected entityId = '';
  protected from = '';
  protected to = '';
  protected readonly validationError = signal('');
  protected readonly validated = signal(false);

  protected search(): void {
    const error = this.validate();
    this.validationError.set(error);
    this.validated.set(!error);
  }

  private validate(): string {
    if (!this.entityName || !this.entityId || !this.from || !this.to) {
      return 'Completá los cuatro filtros para consultar.';
    }
    if (parsePositiveId(this.entityId) === null) {
      return 'Ingresá un ID entero entre 1 y 2147483647.';
    }
    if (!localMinute.test(this.from) || !localMinute.test(this.to)) {
      return 'Ingresá una fecha y hora local válida en ambos campos.';
    }
    if (this.from >= this.to) {
      return 'La fecha y hora desde debe ser anterior a la fecha y hora hasta.';
    }
    return '';
  }
}
