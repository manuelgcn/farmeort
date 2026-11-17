import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule, NgForm } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { ErrorService } from '../../../../core/services/error.service';
import { Skill } from '../../../skills/models/skill.model';
import { SkillService } from '../../../skills/services/skill.service';
import { PlayerSkill } from '../../models/player-skill.model';
import { PlayerSkillService } from '../../services/player-skill.service';

interface RepertoireRow extends PlayerSkill {
  skill?: Skill;
}

@Component({
  selector: 'app-my-skill-list',
  imports: [FormsModule],
  templateUrl: './my-skill-list.component.html',
})
export class MySkillListComponent implements OnInit {
  private readonly repertoire = inject(PlayerSkillService);
  private readonly catalogue = inject(SkillService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loading = signal(false);
  protected readonly failed = signal(false);
  protected readonly rows = signal<RepertoireRow[]>([]);
  private readonly skills = signal<Skill[]>([]);
  // Las inactivas se listan deshabilitadas para indicar por qué no se pueden declarar (2.2).
  protected readonly undeclaredSkills = computed(() => {
    const declared = new Set(this.rows().map((entry) => entry.skillId));
    return this.skills().filter((skill) => !declared.has(skill.id));
  });
  protected readonly availableSkills = computed(() =>
    this.undeclaredSkills().filter((skill) => skill.isActive),
  );
  protected readonly hasInactiveSkills = computed(
    () => this.availableSkills().length < this.undeclaredSkills().length,
  );
  protected readonly saving = signal(false);
  protected readonly removingId = signal<number | null>(null);
  protected readonly pendingRemoval = signal<RepertoireRow | null>(null);
  protected readonly busy = computed(
    () => this.saving() || this.removingId() !== null || this.pendingRemoval() !== null,
  );
  protected draft = {
    skillId: null as number | null,
    level: null as number | null,
    declarationDate: '',
  };

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    if (this.loading() || this.busy()) return;
    this.errors.clear();
    this.loading.set(true);
    this.failed.set(false);
    forkJoin({
      declarations: this.repertoire.getAll(),
      // Sin filtro active: desactivar una skill no elimina las declaraciones anteriores.
      skills: this.catalogue.getAll(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ declarations, skills }) => {
          this.skills.set(skills);
          const byId = new Map(skills.map((skill) => [skill.id, skill]));
          this.rows.set(
            declarations.map((entry) => ({ ...entry, skill: byId.get(entry.skillId) })),
          );
          if (!this.availableSkills().some((skill) => skill.id === this.draft.skillId)) {
            this.draft.skillId = null;
          }
          this.loading.set(false);
        },
        error: () => {
          // El interceptor muestra message y details; un fallo del catálogo también es error.
          this.failed.set(true);
          this.loading.set(false);
        },
      });
  }

  protected today(): string {
    const date = new Date();
    return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
  }

  protected validLevel(): boolean {
    const level = this.draft.level;
    return level !== null && Number.isInteger(level) && level >= 1 && level <= 5;
  }

  protected validDeclarationDate(): boolean {
    const value = this.draft.declarationDate;
    return value !== '' && value <= this.today();
  }

  protected declare(form: NgForm): void {
    if (this.loading() || this.failed() || this.busy()) return;
    const { skillId, level, declarationDate } = this.draft;
    if (
      form.invalid ||
      !this.validLevel() ||
      !this.validDeclarationDate() ||
      !this.availableSkills().some((skill) => skill.id === skillId)
    ) {
      form.control.markAllAsTouched();
      return;
    }
    if (skillId === null || level === null) return;
    this.errors.clear();
    this.saving.set(true);
    // DateOnly viaja como el calendario ingresado, sin convertirlo a un instante.
    this.repertoire
      .add({ skillId, level, declarationDate })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (declaration) => {
          this.rows.update((rows) => [
            ...rows,
            {
              ...declaration,
              skill: this.skills().find((skill) => skill.id === declaration.skillId),
            },
          ]);
          this.draft = { skillId: null, level: null, declarationDate: '' };
          form.resetForm(this.draft);
          this.saving.set(false);
        },
        error: (response: HttpErrorResponse) => {
          this.saving.set(false);
          // 409 (skill desactivada o declarada desde otra sesión): el catálogo y el repertorio quedaron viejos.
          // load() limpia la alerta, así que se vuelve a mostrar el motivo.
          if (response.status === 409) {
            this.load();
            this.errors.show(response);
          }
        },
      });
  }

  protected calendarDate(value: string): string {
    // declarationDate es DateOnly: se formatea el calendario sin convertir a una zona horaria.
    const [year, month, day] = value.split('-');
    return `${day}/${month}/${year}`;
  }

  protected remove(entry: RepertoireRow): void {
    if (this.loading() || this.failed() || this.busy()) return;
    this.pendingRemoval.set(entry);
  }

  protected confirmRemoval(): void {
    const entry = this.pendingRemoval();
    if (!entry || this.loading() || this.failed() || this.saving() || this.removingId() !== null)
      return;
    this.errors.clear();
    this.removingId.set(entry.skillId);
    this.pendingRemoval.set(null);
    this.repertoire
      .remove(entry.skillId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.removingId.set(null);
          this.load();
        },
        // La declaración permanece visible; el interceptor muestra el motivo de la API.
        error: () => this.removingId.set(null),
      });
  }
}
