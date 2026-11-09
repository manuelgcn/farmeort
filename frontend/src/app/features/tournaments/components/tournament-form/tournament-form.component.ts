import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';

const calendarDate = /^(?!0000)\d{4}-\d{2}-\d{2}$/;

@Component({
  selector: 'app-tournament-form',
  imports: [FormsModule, RouterLink],
  templateUrl: './tournament-form.component.html',
})
export class TournamentFormComponent {
  private readonly route = inject(ActivatedRoute);
  protected readonly isEdit = this.route.snapshot.paramMap.has('id');
  protected readonly validationError = signal('');
  protected readonly organizers = signal<{ id: number; nickname: string }[]>([]);
  protected readonly acceptedRegistrations = signal(0);
  protected draft = {
    code: '',
    name: '',
    description: '',
    startDate: '',
    endDate: '',
    capacity: null as number | null,
    organizerId: null as number | null,
  };

  protected today(): string {
    const date = new Date();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${date.getFullYear()}-${month}-${day}`;
  }

  protected submit(): void {
    this.validationError.set(this.validate());
  }

  private validate(): string {
    const { code, name, description, startDate, endDate, capacity, organizerId } = this.draft;
    if (!/^[\p{L}\p{Nd}]{5,20}$/u.test(code.trim())) {
      return 'El código debe tener entre 5 y 20 letras o números.';
    }
    if (name.trim().length < 5 || name.trim().length > 60) {
      return 'El nombre debe tener entre 5 y 60 caracteres.';
    }
    if (description.trim().length < 20 || description.trim().length > 500) {
      return 'La descripción debe tener entre 20 y 500 caracteres.';
    }
    if (!calendarDate.test(startDate) || !calendarDate.test(endDate)) {
      return 'Ingresá fechas de inicio y fin válidas.';
    }
    if (!this.isEdit && startDate < this.today()) {
      return 'La fecha de inicio no puede ser anterior a hoy.';
    }
    if (endDate <= startDate) {
      return 'La fecha de fin debe ser posterior a la de inicio.';
    }
    if (capacity === null || ![4, 8, 16, 32, 64].includes(capacity)) {
      return 'El cupo debe ser 4, 8, 16, 32 o 64.';
    }
    if (capacity < this.acceptedRegistrations()) {
      return `El cupo no puede ser menor que las ${this.acceptedRegistrations()} inscripciones aceptadas.`;
    }
    if (!this.organizers().some((organizer) => organizer.id === organizerId)) {
      return 'Seleccioná un organizador.';
    }
    return '';
  }
}
