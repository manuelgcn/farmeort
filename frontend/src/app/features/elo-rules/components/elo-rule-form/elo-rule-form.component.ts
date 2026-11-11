import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ErrorService } from '../../../../core/services/error.service';
import { parsePositiveId } from '../../../../shared/utils/positive-id';
import { EloRuleService } from '../../services/elo-rule.service';

// Alta (/elo-rules/new) y modificación (/elo-rules/:id/edit) del Administrador.
@Component({
  selector: 'app-elo-rule-form',
  imports: [FormsModule, RouterLink],
  templateUrl: './elo-rule-form.component.html',
})
export class EloRuleFormComponent implements OnInit {
  private readonly ruleService = inject(EloRuleService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly errors = inject(ErrorService);
  private readonly params = inject(ActivatedRoute).snapshot.paramMap;

  // Por la ruta y no por el id: /elo-rules/abc/edit no debe convertirse en un alta.
  protected readonly isEdit = this.params.has('id');
  protected readonly id = parsePositiveId(this.params.get('id') ?? '');
  protected readonly hasValidId = this.id !== null;

  // kFactor arranca vacío para que el formulario exija cargarlo (0 es un valor válido).
  rule = { name: '', kFactor: null as number | null };

  readonly loading = signal(this.isEdit);
  readonly failed = signal(false);
  readonly saving = signal(false);

  ngOnInit(): void {
    if (this.id !== null) {
      this.load(this.id);
    } else if (this.isEdit) {
      this.failed.set(true);
      this.loading.set(false);
    }
  }

  load(id: number): void {
    this.errors.clear();
    this.loading.set(true);
    this.failed.set(false);
    this.ruleService
      .getById(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ name, kFactor }) => {
          this.rule = { name, kFactor };
          this.loading.set(false);
        },
        error: () => {
          this.failed.set(true);
          this.loading.set(false);
        },
      });
  }

  // min y max no rechazan decimales, y la API espera un entero.
  protected kFactorIsInteger(): boolean {
    return Number.isInteger(this.rule.kFactor);
  }

  submit(): void {
    this.saving.set(true);
    // El botón solo se habilita con el formulario válido: kFactor ya es un entero.
    const request = { name: this.rule.name, kFactor: this.rule.kFactor as number };
    const call =
      this.id === null
        ? this.ruleService.create(request)
        : this.ruleService.update(this.id, request);
    // El rechazo (409 por nombre duplicado, 400 por rangos) lo muestra el interceptor.
    // takeUntilDestroyed: si el usuario ya salió del formulario, la respuesta no lo redirige.
    call.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.router.navigateByUrl('/elo-rules'),
      error: () => this.saving.set(false),
    });
  }
}
