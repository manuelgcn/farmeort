import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { SkillCategory, skillCategories, SkillRequest } from '../../models/skill.model';
import { SkillService } from '../../services/skill.service';

// Alta (/skills/new) y modificación (/skills/:id/edit) del Administrador.
@Component({
  selector: 'app-skill-form',
  imports: [FormsModule, RouterLink],
  templateUrl: './skill-form.component.html',
})
export class SkillFormComponent implements OnInit {
  private readonly skillService = inject(SkillService);
  private readonly router = inject(Router);
  private readonly id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id')) || null;

  protected readonly categories = skillCategories;
  protected readonly difficulties = [1, 2, 3, 4, 5];
  protected readonly isEdit = this.id !== null;
  // Como el dominio: recorta espacios y acepta letras y dígitos Unicode (char.IsLetterOrDigit), p. ej. Ñ o á.
  protected readonly codePattern = /^\s*[\p{L}\p{Nd}]{5,20}\s*$/u;

  // category y difficulty arrancan vacíos para que el formulario exija elegirlos.
  skill: SkillFormModel = { code: '', name: '', description: '', category: '', difficulty: null };

  readonly loading = signal(this.isEdit);
  readonly failed = signal(false);
  readonly saving = signal(false);

  ngOnInit(): void {
    if (this.id !== null) {
      this.load(this.id);
    }
  }

  load(id: number): void {
    this.loading.set(true);
    this.failed.set(false);
    this.skillService.getById(id).subscribe({
      next: ({ code, name, description, category, difficulty }) => {
        this.skill = { code, name, description, category, difficulty };
        this.loading.set(false);
      },
      error: () => {
        this.failed.set(true);
        this.loading.set(false);
      },
    });
  }

  submit(): void {
    this.saving.set(true);
    // El botón solo se habilita con el formulario válido: categoría y dificultad ya están elegidas.
    const skill = this.skill as SkillRequest;
    const request =
      this.id === null ? this.skillService.create(skill) : this.skillService.update(this.id, skill);
    // El rechazo (409 por código duplicado, 400 por rangos) lo muestra el interceptor.
    request.subscribe({
      next: () => this.router.navigateByUrl('/skills'),
      error: () => this.saving.set(false),
    });
  }
}

type SkillFormModel = Omit<SkillRequest, 'category' | 'difficulty'> & {
  category: SkillCategory | '';
  difficulty: number | null;
};
