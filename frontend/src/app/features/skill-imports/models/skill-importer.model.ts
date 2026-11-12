// Respuesta de GET /skill-importers: cada plugin declara su nombre y sus parámetros.
export interface SkillImporterParameter {
  name: string;
  label: string;
  type: string; // Hoy solo 'Text', pero lo declara el plugin y puede crecer.
  required: boolean;
}

export interface SkillImporter {
  name: string;
  parameters: SkillImporterParameter[];
}

// Respuesta de POST /skill-importers/{name}/imports.
export interface SkillImportResult {
  imported: number;
  rejected: { position: number; code: string | null; reason: string }[];
}
