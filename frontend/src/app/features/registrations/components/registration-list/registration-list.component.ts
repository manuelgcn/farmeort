import { DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Role } from '../../../../core/models/session.model';
import { AuthService } from '../../../../core/services/auth.service';
import { ErrorService } from '../../../../core/services/error.service';
import { TournamentSummary } from '../../../tournaments/models/tournament.model';
import { TournamentService } from '../../../tournaments/services/tournament.service';
import {
  RegistrationEntry,
  RegistrationStatus,
  registrationStatuses,
  registrationStatusNames,
} from '../../models/registration.model';
import { RegistrationService } from '../../services/registration.service';

type ListResult = { kind: 'loading' | 'error' } | { kind: 'ready'; entries: RegistrationEntry[] };

const scopeTexts: Record<Role, string> = {
  Player: 'Ves tus inscripciones.',
  Organizer: 'Ves las inscripciones de los torneos que organizás.',
  Administrator: 'Ves las inscripciones de todos los torneos.',
};

@Component({
  selector: 'app-registration-list',
  imports: [DatePipe, FormsModule, RouterLink],
  templateUrl: './registration-list.component.html',
})
export class RegistrationListComponent implements OnInit {
  private readonly service = inject(RegistrationService);
  private readonly tournamentService = inject(TournamentService);
  private readonly errors = inject(ErrorService);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  protected tournamentId = '';
  protected status: RegistrationStatus | '' = '';
  protected from = '';
  protected to = '';
  protected readonly statuses = registrationStatuses;
  protected readonly statusNames = registrationStatusNames;
  protected readonly scopeText = scopeTexts[this.auth.user()?.role ?? 'Player'];
  // Todos los torneos: si el Organizador elige uno ajeno, la API lo rechaza con su motivo.
  protected readonly tournaments = signal<TournamentSummary[]>([]);
  protected readonly tournamentsFailed = signal(false);
  protected readonly validationError = signal('');
  protected readonly result = signal<ListResult>({ kind: 'loading' });

  ngOnInit(): void {
    this.loadTournaments();
    this.search();
  }

  // Opciones del filtro de torneo; reintentar no toca los filtros ya elegidos.
  protected loadTournaments(): void {
    this.tournamentsFailed.set(false);
    this.errors.clear();
    this.tournamentService
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tournaments) => this.tournaments.set(tournaments),
        error: () => this.tournamentsFailed.set(true),
      });
  }

  protected search(): void {
    if (this.from && this.to && this.to < this.from) {
      this.validationError.set('La fecha hasta no puede ser anterior a la fecha desde.');
      return;
    }

    this.validationError.set('');
    this.errors.clear();
    this.result.set({ kind: 'loading' });
    this.service
      .getAll({
        tournamentId: Number(this.tournamentId) || undefined,
        status: this.status || undefined,
        from: this.from || undefined,
        to: this.to || undefined,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (entries) => this.result.set({ kind: 'ready', entries }),
        error: () => this.result.set({ kind: 'error' }),
      });
  }
}
