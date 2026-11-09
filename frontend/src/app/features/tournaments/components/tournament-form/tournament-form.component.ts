import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { forkJoin, of, Subscription } from 'rxjs';
import { ErrorService } from '../../../../core/services/error.service';
import { EloRule } from '../../../../shared/models/elo-rule.model';
import { parsePositiveId } from '../../../../shared/utils/positive-id';
import { EloRuleService } from '../../../elo-rules/services/elo-rule.service';
import { User } from '../../../users/models/user.model';
import { UserService } from '../../../users/services/user.service';
import { TournamentRequest } from '../../models/tournament.model';
import { TournamentService } from '../../services/tournament.service';

const calendarDate = /^(?!0000)\d{4}-\d{2}-\d{2}$/;
const seededEloRuleId = 1; // ID fijado por la migración AddEloRules.

@Component({
  selector: 'app-tournament-form',
  imports: [FormsModule, RouterLink],
  templateUrl: './tournament-form.component.html',
})
export class TournamentFormComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly tournaments = inject(TournamentService);
  private readonly users = inject(UserService);
  private readonly rules = inject(EloRuleService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);
  private loadRequest?: Subscription;
  private saveRequest?: Subscription;

  protected readonly isEdit = this.route.snapshot.paramMap.has('id');
  protected tournamentId: number | null = null;
  protected readonly validationError = signal('');
  protected readonly organizers = signal<User[]>([]);
  protected readonly acceptedRegistrations = signal(0);
  protected readonly eloRule = signal<EloRule | null>(null);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly loadError = signal('');
  protected draft = {
    code: '',
    name: '',
    description: '',
    startDate: '',
    endDate: '',
    capacity: null as number | null,
    organizerId: null as number | null,
  };

  ngOnInit(): void {
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.saveRequest?.unsubscribe();
      this.saving.set(false);
      this.tournamentId = parsePositiveId(params.get('id') ?? '');
      this.load();
    });
  }

  protected load(): void {
    this.loadRequest?.unsubscribe();
    this.errors.clear();
    this.validationError.set('');
    this.loadError.set('');
    this.eloRule.set(null);
    const id = this.tournamentId;
    if (this.isEdit && id === null) {
      this.loadError.set('El identificador del torneo debe ser un entero positivo válido.');
      this.loading.set(false);
      return;
    }

    this.loading.set(true);
    this.loadRequest = forkJoin({
      users: this.users.getAll(),
      detail: id === null ? of(null) : this.tournaments.getById(id),
      seededRule: id === null ? this.rules.getById(seededEloRuleId) : of(null),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ users, detail, seededRule }) => {
          this.loading.set(false);
          if (detail && detail.status !== 'Open') {
            this.loadError.set('Solo se puede editar un torneo Abierto.');
            return;
          }

          const rule = detail ? detail.eloRule : seededRule;
          if (!rule || !Number.isInteger(rule.id) || rule.id <= 0) {
            this.loadError.set(
              detail
                ? 'El torneo no tiene una regla de ELO válida.'
                : 'La regla de ELO sembrada no es válida.',
            );
            return;
          }

          this.eloRule.set(rule);
          this.organizers.set(users.filter(({ role }) => role === 'Organizer'));
          if (detail) {
            const { code, name, description, startDate, endDate, capacity, organizerId } = detail;
            this.draft = { code, name, description, startDate, endDate, capacity, organizerId };
            this.acceptedRegistrations.set(detail.acceptedRegistrations);
          }
        },
        error: () => {
          this.loading.set(false);
          this.loadError.set('No se pudieron cargar los datos del formulario.');
        },
      });
  }

  protected today(): string {
    const date = new Date();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${date.getFullYear()}-${month}-${day}`;
  }

  protected submit(): void {
    const rule = this.eloRule();
    if (this.loading() || this.saving() || this.loadError() || !rule) return;
    this.errors.clear();
    const request = this.readRequest(rule.id);
    if (typeof request === 'string') {
      this.validationError.set(request);
      return;
    }

    this.validationError.set('');
    this.saving.set(true);
    const id = this.tournamentId;
    this.saveRequest = (
      id === null ? this.tournaments.create(request) : this.tournaments.update(id, request)
    )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (saved) => void this.router.navigate(['/tournaments', saved.id]),
        error: () => this.saving.set(false),
      });
  }

  private readRequest(eloRuleId: number): TournamentRequest | string {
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
    if (
      organizerId === null ||
      !this.organizers().some((organizer) => organizer.id === organizerId)
    ) {
      return 'Seleccioná un organizador.';
    }
    return {
      code: code.trim(),
      name: name.trim(),
      description: description.trim(),
      startDate,
      endDate,
      capacity,
      organizerId,
      eloRuleId,
    };
  }
}
