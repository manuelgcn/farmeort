import { Component, DestroyRef, inject, input, OnInit, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable } from 'rxjs';
import { ErrorService } from '../../../../core/services/error.service';
import { Registration } from '../../../registrations/models/registration.model';
import { RegistrationService } from '../../../registrations/services/registration.service';
import { TournamentDetail } from '../../models/tournament-detail.model';
import { tournamentStatusNames } from '../../models/tournament.model';

// Los botones no se ocultan por estado, cupo o repertorio: la API decide y el rechazo muestra su
// motivo (mismo criterio que lanzar skill).
@Component({
  selector: 'app-tournament-registration',
  templateUrl: './tournament-registration.component.html',
})
export class TournamentRegistrationComponent implements OnInit {
  private readonly service = inject(RegistrationService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);

  readonly tournament = input.required<TournamentDetail>();
  readonly loading = input(false);
  readonly updated = output<void>();

  protected readonly statusNames = tournamentStatusNames;
  // Id de la inscripción Accepted propia: null si no hay, undefined mientras se consulta.
  protected readonly registrationId = signal<number | null | undefined>(undefined);
  protected readonly lookupFailed = signal(false);
  protected readonly saving = signal<'register' | 'cancel' | null>(null);

  ngOnInit(): void {
    this.lookup();
  }

  // El detalle no trae el id de la inscripción; para el Jugador la API devuelve solo las propias.
  protected lookup(): void {
    this.lookupFailed.set(false);
    this.errors.clear();
    this.registrationId.set(undefined);
    this.service
      .getAll({ tournamentId: this.tournament().id, status: 'Accepted' })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ([own]) => this.registrationId.set(own?.id ?? null),
        error: () => this.lookupFailed.set(true),
      });
  }

  protected register(): void {
    if (this.busy()) return;
    this.run('register', this.service.register(this.tournament().id), (r) =>
      this.registrationId.set(r.id),
    );
  }

  protected cancel(): void {
    const id = this.registrationId();
    if (this.busy() || !id) return;
    if (!confirm(`¿Cancelar tu inscripción al torneo «${this.tournament().name}»?`)) return;
    this.run('cancel', this.service.cancel(this.tournament().id, id), () =>
      this.registrationId.set(null),
    );
  }

  protected busy(): boolean {
    return this.saving() !== null || this.loading();
  }

  private run(
    action: 'register' | 'cancel',
    request: Observable<Registration>,
    done: (registration: Registration) => void,
  ): void {
    this.errors.clear();
    this.saving.set(action);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (registration) => {
        done(registration);
        this.saving.set(null);
        this.updated.emit();
      },
      error: () => {
        this.saving.set(null);
        this.nameMissingSkills();
      },
    });
  }

  // El mensaje de la API lista los ids que faltan (especificación 3.8); el interceptor ya lo
  // mostró, y acá se agregan como details con el nombre y el código que trae el detalle.
  // Límite conocido: depende del texto del mensaje (si cambia, solo se ve el mensaje); si la API
  // pasa los ids a details, leerlos de ahí.
  private nameMissingSkills(): void {
    const error = this.errors.current();
    if (error?.error !== 'MandatorySkillsNotDeclared') return;
    const ids = error.message.match(/\d+/g)?.map(Number) ?? [];
    const missing = this.tournament().mandatorySkills.filter((skill) => ids.includes(skill.id));
    if (missing.length > 0) {
      this.errors.current.set({
        ...error,
        details: missing.map((skill) => `${skill.name} (${skill.code})`),
      });
    }
  }
}
