import { TournamentDetail } from '../../src/app/features/tournaments/models/tournament-detail.model';

// Datos sintéticos para presentación: no describen respuestas reales de OD2-109.
const base: TournamentDetail = {
  id: 901,
  code: 'QA119SUSP',
  name: 'QA119 Suspendido con motivo',
  description: 'Fixture frontend aislado de lectura de suspensión. No proviene de la API real.',
  status: 'Suspended',
  startDate: '2030-04-01',
  endDate: '2030-04-05',
  capacity: 4,
  acceptedRegistrations: 1,
  organizerId: 2,
  organizerName: 'Organizador de prueba',
  eloRule: { id: 2, name: 'QA119 K cero', kFactor: 0 },
  mandatorySkills: [],
  players: [
    { id: 4, nickname: 'QA119Aceptado', elo: 1216, status: 'Accepted' },
    { id: 7, nickname: 'QA119Eliminado', elo: 1184, status: 'Eliminated' },
  ],
  rounds: [
    {
      id: 1,
      number: 1,
      battles: [
        {
          id: 1,
          status: 'Finished',
          participants: [
            {
              registrationId: 1,
              playerId: 4,
              nickname: 'QA119Aceptado',
              eloBefore: 1200,
              playsFirst: true,
            },
            {
              registrationId: 2,
              playerId: 7,
              nickname: 'QA119Eliminado',
              eloBefore: 1200,
              playsFirst: false,
            },
          ],
          winnerId: 4,
        },
      ],
    },
  ],
};

// 200 caracteres, con salto de línea, palabra larga y marcado que debe mostrarse como texto.
export const longReason =
  'Corte de energía.\n' + '<img src=x onerror=alert(1)> ' + 'Reprogramación'.repeat(12);

export const fixtures: TournamentDetail[] = [
  { ...base, suspensionReason: 'Interrupción del suministro eléctrico en la sede.' },
  {
    ...base,
    id: 902,
    code: 'QA119LARGO',
    name: 'QA119 Motivo largo y texto seguro',
    suspensionReason: longReason.slice(0, 200),
  },
  { ...base, id: 903, code: 'QA119AUSENTE', name: 'QA119 Motivo ausente' },
  { ...base, id: 904, code: 'QA119NULL', name: 'QA119 Motivo nulo', suspensionReason: null },
  { ...base, id: 905, code: 'QA119ACTUAL', name: 'QA119 Respuesta actual', status: 'Open' },
  {
    ...base,
    id: 906,
    code: 'QA119NOACTIVO',
    name: 'QA119 Motivo no vigente',
    status: 'InProgress',
    suspensionReason: 'Este motivo anterior no debe mostrarse.',
  },
];
