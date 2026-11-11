export const userNamePattern = /\S/;
// El dominio usa char.IsLetterOrDigit por unidad UTF-16 y rechaza los pares sustitutos.
// El patrón reproduce esa restricción: el lookahead limita cada carácter al plano básico.
export const userNicknamePattern = /^(?:(?=[\u0000-\uffff])[\p{L}\p{Nd}]){3,20}$/u;

export function validUserPassword(value: string): boolean {
  if (value.length < 15 || value.length > 25) return false;
  // PasswordPolicy clasifica cada char UTF-16 y no recorta los espacios.
  const characters = value.split('');
  return [/\p{Lu}/u, /\p{Ll}/u, /\p{Nd}/u, /[\p{P}\p{S}]/u].every((category) =>
    characters.some((character) => category.test(character)),
  );
}

export function validUserBirthDate(value: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value) || value === '0001-01-01') return false;
  const [year, month, day] = value.split('-').map(Number);
  const birth = calendarDate(year, month, day);
  if (year < 1 || birth.getUTCMonth() + 1 !== month || birth.getUTCDate() !== day) return false;

  const anniversaryYear = year + 13;
  // DateTime.AddYears ajusta el 29/2 al 28/2 si el año de destino no es bisiesto.
  const anniversaryDay = Math.min(day, calendarDate(anniversaryYear, month + 1, 0).getUTCDate());
  const today = new Date();
  return (
    calendarDate(anniversaryYear, month, anniversaryDay) <=
    calendarDate(today.getFullYear(), today.getMonth() + 1, today.getDate())
  );
}

function calendarDate(year: number, month: number, day: number): Date {
  const date = new Date(0);
  date.setUTCFullYear(year, month - 1, day);
  return date;
}
