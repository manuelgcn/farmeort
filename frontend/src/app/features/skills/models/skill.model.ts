export type SkillCategory = 'Gestual' | 'Vocal' | 'Baile' | 'Meme';

export const skillCategories: SkillCategory[] = ['Gestual', 'Vocal', 'Baile', 'Meme'];

export interface Skill {
  id: number;
  code: string;
  name: string;
  description: string;
  category: SkillCategory;
  difficulty: number;
  isActive: boolean;
}

// Body de POST y PUT /skills: el estado no se envía (nace Activa y se cambia con PATCH).
export type SkillRequest = Omit<Skill, 'id' | 'isActive'>;

// Query de GET /skills; los filtros vacíos no se envían.
export interface SkillFilters {
  active?: boolean;
  category?: SkillCategory;
  difficulty?: number;
  name?: string;
}
