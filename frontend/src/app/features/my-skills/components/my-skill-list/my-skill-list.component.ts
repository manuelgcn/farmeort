import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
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

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    if (this.loading()) return;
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
          const byId = new Map(skills.map((skill) => [skill.id, skill]));
          this.rows.set(
            declarations.map((entry) => ({ ...entry, skill: byId.get(entry.skillId) })),
          );
          this.loading.set(false);
        },
        error: () => {
          // El interceptor muestra message y details; un fallo del catálogo también es error.
          this.failed.set(true);
          this.loading.set(false);
        },
      });
  }

  protected calendarDate(value: string): string {
    // declarationDate es DateOnly: se formatea el calendario sin convertir a una zona horaria.
    const [year, month, day] = value.split('-');
    return `${day}/${month}/${year}`;
  }
}
