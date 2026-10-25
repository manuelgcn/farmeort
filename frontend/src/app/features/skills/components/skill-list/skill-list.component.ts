import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { AuthService } from '../../../../core/services/auth.service';
import { Skill, SkillCategory, skillCategories, SkillFilters } from '../../models/skill.model';
import { SkillService } from '../../services/skill.service';

@Component({
  selector: 'app-skill-list',
  imports: [FormsModule, RouterLink],
  templateUrl: './skill-list.component.html',
})
export class SkillListComponent implements OnInit {
  private readonly skillService = inject(SkillService);
  private readonly auth = inject(AuthService);

  protected readonly categories = skillCategories;
  protected readonly difficulties = [1, 2, 3, 4, 5];
  protected readonly isAdmin = computed(() => this.auth.user()?.role === 'Administrator');

  // Los selects vacíos valen '' y no se envían; activo viaja como texto porque el select no tiene booleanos.
  name = '';
  category: SkillCategory | '' = '';
  difficulty: number | '' = '';
  active: 'true' | 'false' | '' = '';

  readonly skills = signal<Skill[]>([]);
  readonly loading = signal(true);
  readonly failed = signal(false);
  // Id de la skill cuyo PATCH está en curso, para no mandarlo dos veces.
  readonly toggling = signal<number | null>(null);
  private request?: Subscription;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.failed.set(false);
    // Una consulta anterior que responda tarde pisaría el resultado de los filtros actuales.
    this.request?.unsubscribe();
    // El rechazo (message y details) lo muestra el interceptor de errores.
    this.request = this.skillService.getAll(this.filters()).subscribe({
      next: (skills) => {
        this.skills.set(skills);
        this.loading.set(false);
      },
      error: () => {
        this.failed.set(true);
        this.loading.set(false);
      },
    });
  }

  clearFilters(): void {
    this.name = '';
    this.category = '';
    this.difficulty = '';
    this.active = '';
    this.load();
  }

  toggleActive(skill: Skill): void {
    const action = skill.isActive ? 'Desactivar' : 'Activar';
    if (!confirm(`¿${action} la skill ${skill.name} (${skill.code})?`)) {
      return;
    }
    this.toggling.set(skill.id);
    this.skillService.setActive(skill.id, !skill.isActive).subscribe({
      next: (updated) => {
        this.skills.update((skills) => skills.map((s) => (s.id === updated.id ? updated : s)));
        this.toggling.set(null);
      },
      error: () => this.toggling.set(null), // El interceptor ya mostró el motivo.
    });
  }

  private filters(): SkillFilters {
    return {
      name: this.name.trim() || undefined,
      category: this.category || undefined,
      difficulty: this.difficulty || undefined,
      active: this.active === '' ? undefined : this.active === 'true',
    };
  }
}
