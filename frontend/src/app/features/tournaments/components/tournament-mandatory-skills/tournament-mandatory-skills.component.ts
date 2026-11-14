import {
  Component,
  computed,
  DestroyRef,
  inject,
  input,
  linkedSignal,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ErrorService } from '../../../../core/services/error.service';
import { Skill } from '../../../skills/models/skill.model';
import { SkillService } from '../../../skills/services/skill.service';
import { TournamentDetail } from '../../models/tournament-detail.model';
import { TournamentService } from '../../services/tournament.service';

@Component({
  selector: 'app-tournament-mandatory-skills',
  templateUrl: './tournament-mandatory-skills.component.html',
})
export class TournamentMandatorySkillsComponent implements OnInit {
  private readonly service = inject(TournamentService);
  private readonly skillService = inject(SkillService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);

  readonly tournament = input.required<TournamentDetail>();
  readonly loading = input(false);
  readonly updated = output<void>();

  protected readonly activeSkills = signal<Skill[]>([]);
  protected readonly loadingSkills = signal(false);
  protected readonly skillsFailed = signal(false);
  protected readonly saving = signal(false);
  // Se reinicia con lo guardado cada vez que el padre recarga el detalle.
  protected readonly selectedIds = linkedSignal(() =>
    this.tournament().mandatorySkills.map((skill) => skill.id),
  );

  // Las ya asociadas siguen en la lista aunque se hayan desactivado: la API permite conservarlas.
  protected readonly options = computed(() => {
    const current = this.tournament().mandatorySkills;
    return [...current, ...this.activeSkills().filter((s) => !current.some((c) => c.id === s.id))];
  });

  protected readonly unchanged = computed(() => {
    const saved = this.tournament().mandatorySkills.map((skill) => skill.id);
    const selected = this.selectedIds();
    return saved.length === selected.length && saved.every((id, i) => id === selected[i]);
  });

  ngOnInit(): void {
    this.loadSkills();
  }

  protected loadSkills(): void {
    // Al reintentar, la alerta del GET fallido anterior no debe quedar visible.
    this.errors.clear();
    this.skillsFailed.set(false);
    this.loadingSkills.set(true);
    this.skillService
      .getAll({ active: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (skills) => {
          this.activeSkills.set(skills);
          this.loadingSkills.set(false);
        },
        error: () => {
          this.skillsFailed.set(true);
          this.loadingSkills.set(false);
        },
      });
  }

  // Conserva el orden de los clics: la API devuelve las obligatorias en el orden en que se definieron.
  protected toggle(id: number, checked: boolean): void {
    this.selectedIds.update((ids) => (checked ? [...ids, id] : ids.filter((x) => x !== id)));
  }

  protected save(): void {
    if (this.saving() || this.loading()) return;
    this.errors.clear();
    this.saving.set(true);
    this.service
      .setMandatorySkills(this.tournament().id, this.selectedIds())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.updated.emit();
          this.saving.set(false);
        },
        error: () => this.saving.set(false),
      });
  }
}
