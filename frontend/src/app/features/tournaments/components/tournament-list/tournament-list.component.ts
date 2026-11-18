import { DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { AuthService } from '../../../../core/services/auth.service';
import { ErrorService } from '../../../../core/services/error.service';
import { parsePositiveId } from '../../../../shared/utils/positive-id';
import { Skill } from '../../../skills/models/skill.model';
import { SkillService } from '../../../skills/services/skill.service';
import {
  TournamentFilters,
  TournamentFilterStatus,
  TournamentSummary,
  tournamentFilterStatuses,
  tournamentStatusNames,
} from '../../models/tournament.model';
import { TournamentService } from '../../services/tournament.service';
import { TournamentStatusComponent } from '../tournament-status/tournament-status.component';

@Component({
  selector: 'app-tournament-list',
  imports: [DatePipe, FormsModule, RouterLink, TournamentStatusComponent],
  templateUrl: './tournament-list.component.html',
})
export class TournamentListComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly service = inject(TournamentService);
  private readonly skillService = inject(SkillService);
  private readonly errors = inject(ErrorService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly statuses = tournamentFilterStatuses;
  protected readonly statusNames = tournamentStatusNames;
  readonly tournaments = signal<TournamentSummary[]>([]);
  readonly skills = signal<Skill[]>([]);
  readonly loading = signal(false);
  readonly failed = signal(false);
  readonly skillsLoading = signal(false);
  readonly skillsFailed = signal(false);
  readonly validationError = signal('');
  readonly invalidQuery = signal(false);
  readonly applied = signal<TournamentFilters>({});

  // Borrador: escribir no cambia ni la URL ni la última búsqueda aplicada.
  name = '';
  status = '';
  from = '';
  to = '';
  mandatorySkillId = '';
  private request?: Subscription;

  ngOnInit(): void {
    this.loadSkills();
    this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.name = params.get('name') ?? '';
      this.status = params.get('status') ?? '';
      this.from = params.get('from') ?? '';
      this.to = params.get('to') ?? '';
      this.mandatorySkillId = params.get('mandatorySkillId') ?? '';
      this.request?.unsubscribe();
      const error = this.validate();
      this.validationError.set(error);
      this.invalidQuery.set(!!error);
      if (error) {
        this.loading.set(false);
        this.failed.set(false);
        this.tournaments.set([]);
        return;
      }
      this.applied.set(this.filters());
      this.load();
    });
  }

  search(form: NgForm): void {
    const error = this.validate();
    this.validationError.set(error || (form.invalid ? 'Revisá los filtros ingresados.' : ''));
    if (error || form.invalid) return;
    this.apply(this.filters());
  }

  clearFilters(): void {
    this.name = this.status = this.from = this.to = this.mandatorySkillId = '';
    this.validationError.set('');
    this.apply({});
  }

  load(): void {
    if (this.invalidQuery()) return;
    this.request?.unsubscribe();
    this.errors.clear();
    this.loading.set(true);
    this.failed.set(false);
    // Cancelar desuscribe también el HTTP: una respuesta antigua no puede pisar la actual.
    // Reintentar usa applied, aunque el formulario tenga cambios todavía no enviados.
    this.request = this.service
      .getAll(this.applied())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tournaments) => {
          this.tournaments.set(tournaments);
          this.loading.set(false);
        },
        error: () => {
          this.failed.set(true);
          this.loading.set(false);
        },
      });
  }

  loadSkills(): void {
    // Si fallaron los torneos, la alerta es la de ellos y la pantalla remite a ella.
    if (!this.failed()) this.errors.clear();
    this.skillsLoading.set(true);
    this.skillsFailed.set(false);
    // Sin active: incluye las inactivas que pueden estar asociadas a torneos históricos.
    this.skillService
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (skills) => {
          this.skills.set(skills);
          this.skillsLoading.set(false);
        },
        error: () => {
          this.skillsFailed.set(true);
          this.skillsLoading.set(false);
        },
      });
  }

  // El nombre si las skills ya cargaron; si no, el id.
  skillLabel(id: number): string {
    const skill = this.skills().find((candidate) => candidate.id === id);
    return skill ? `${skill.name} (${skill.code})` : `#${id}`;
  }

  hasSelectedSkill(): boolean {
    return this.skills().some((skill) => String(skill.id) === this.mandatorySkillId);
  }

  private apply(filters: TournamentFilters): void {
    const url = this.router.createUrlTree([], { relativeTo: this.route, queryParams: filters });
    if (this.router.serializeUrl(url) === this.router.url) {
      this.invalidQuery.set(false);
      this.applied.set(filters);
      this.load();
    } else {
      void this.router.navigateByUrl(url);
    }
  }

  private filters(): TournamentFilters {
    return {
      name: this.name.trim() || undefined,
      status: (this.status || undefined) as TournamentFilterStatus | undefined,
      from: this.from || undefined,
      to: this.to || undefined,
      mandatorySkillId: this.mandatorySkillId ? Number(this.mandatorySkillId) : undefined,
    };
  }

  private validate(): string {
    if (this.status && !tournamentFilterStatuses.some((status) => status === this.status)) {
      return 'El estado del filtro no está soportado.';
    }
    if ((this.from && !isCalendarDate(this.from)) || (this.to && !isCalendarDate(this.to))) {
      return 'Ingresá fechas de calendario válidas en formato AAAA-MM-DD.';
    }
    if (this.from && this.to && this.from > this.to) {
      return 'La fecha desde debe ser anterior o igual a la fecha hasta.';
    }
    if (this.mandatorySkillId && parsePositiveId(this.mandatorySkillId) === null) {
      return 'La skill obligatoria debe tener un identificador entero positivo válido.';
    }
    return '';
  }
}

function isCalendarDate(value: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return false;
  const [year, month, day] = value.split('-').map(Number);
  const leap = year % 4 === 0 && (year % 100 !== 0 || year % 400 === 0);
  const days = [31, leap ? 29 : 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31];
  return year >= 1 && month >= 1 && month <= 12 && day >= 1 && day <= days[month - 1];
}
