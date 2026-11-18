import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ErrorService } from '../../../../core/services/error.service';
import { SkillImporter, SkillImportResult } from '../../models/skill-importer.model';
import { SkillImporterService } from '../../services/skill-importer.service';

// Importación de skills del Administrador. El menú y el formulario salen de lo que declara
// cada plugin en GET /skill-importers: un importador nuevo no toca esta pantalla.
@Component({
  selector: 'app-skill-import',
  imports: [FormsModule],
  templateUrl: './skill-import.component.html',
})
export class SkillImportComponent implements OnInit {
  private readonly importerService = inject(SkillImporterService);
  private readonly errors = inject(ErrorService);
  private readonly destroyRef = inject(DestroyRef);

  readonly importers = signal<SkillImporter[]>([]);
  readonly selected = signal<SkillImporter | null>(null);
  readonly loading = signal(true);
  readonly failed = signal(false);
  readonly importing = signal(false);
  readonly result = signal<SkillImportResult | null>(null);

  // Un valor por parámetro declarado; se rearma al cambiar de importador.
  args: Record<string, string> = {};

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.errors.clear();
    this.loading.set(true);
    this.failed.set(false);
    this.importerService
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (importers) => {
          this.importers.set(importers);
          // Conserva el elegido si sigue instalado; si no, arranca con el primero.
          const current = importers.find((i) => i.name === this.selected()?.name);
          this.select(current ?? importers[0] ?? null);
          this.loading.set(false);
        },
        error: () => {
          this.failed.set(true);
          this.loading.set(false);
        },
      });
  }

  select(importer: SkillImporter | null): void {
    if (importer?.name !== this.selected()?.name) {
      this.errors.clear();
      this.result.set(null);
      this.args = Object.fromEntries((importer?.parameters ?? []).map((p) => [p.name, '']));
    }
    this.selected.set(importer);
  }

  submit(importer: SkillImporter): void {
    this.errors.clear();
    this.result.set(null);
    this.importing.set(true);
    // Solo los declarados; un opcional vacío no se manda (la API lo trata como ausente).
    const args = Object.fromEntries(
      importer.parameters
        .map((p) => [p.name, this.args[p.name] ?? ''] as const)
        .filter(([, value]) => value.trim() !== ''),
    );
    // Un 200 con todas rechazadas también es un resultado; los 400/404 los muestra el interceptor.
    this.importerService
      .import(importer.name, args)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => {
          this.result.set(result);
          this.importing.set(false);
        },
        error: () => this.importing.set(false),
      });
  }
}
