// Los ids de la API son int de C#: enteros positivos hasta 2147483647.
export function parsePositiveId(raw: string): number | null {
  const id = Number(raw);
  return /^\d+$/.test(raw) && id >= 1 && id <= 2147483647 ? id : null;
}
