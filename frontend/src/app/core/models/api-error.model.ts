// Cuerpo de error único de la API (especificación, sección 2.2).
export interface ApiError {
  status: number;
  error: string;
  message: string;
  details: string[];
}
