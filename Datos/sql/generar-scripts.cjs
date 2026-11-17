// Ejecutar desde cualquier directorio: node Datos/sql/generar-scripts.cjs
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { spawnSync } = require('node:child_process');

const schemaPath = path.join(__dirname, 'FarmeORT-vacia.sql');
const result = spawnSync('dotnet', ['ef', 'migrations', 'script',
  '--project', 'src/FarmeORT.DataAccess', '--startup-project', 'src/FarmeORT.WebApi',
  '--output', schemaPath], { cwd: path.resolve(__dirname, '..', '..'), stdio: 'inherit' });
if (result.status !== 0) process.exit(result.status || 1);

const header = `-- OD2-45, OD2-144. Base NUEVA; no ejecutar ambos scripts sobre la misma base.
-- sqlcmd -S .\\SQLEXPRESS -E -C -b -f 65001 -v DatabaseName=FarmeORT -i <este archivo>
:On Error exit
USE [master];
GO
IF DB_ID(N'$(DatabaseName)') IS NOT NULL
    THROW 50000, 'La base ya existe. Elegir un nombre nuevo; no se modificaron datos.', 1;
GO
CREATE DATABASE [$(DatabaseName)];
GO
USE [$(DatabaseName)];
GO
SET XACT_ABORT ON;
GO
SET QUOTED_IDENTIFIER ON;
GO
`;
const schema = '\uFEFF' + header + fs.readFileSync(schemaPath, 'utf8').replace(/^\uFEFF/, '').trimEnd() + '\n';
fs.writeFileSync(schemaPath, schema);

// ASP.NET Identity V3: marcador, PRF SHA512, iteraciones, largo del salt (big endian).
// Cada usuario recibe un salt aleatorio; nunca se guardan contraseñas en texto en SQL.
function hash(password) {
  const salt = crypto.randomBytes(16);
  const header = Buffer.alloc(13);
  header[0] = 1;
  header.writeUInt32BE(2, 1);
  header.writeUInt32BE(100000, 5);
  header.writeUInt32BE(salt.length, 9);
  return Buffer.concat([header, salt, crypto.pbkdf2Sync(password, salt, 100000, 32, 'sha512')]).toString('base64');
}
const sql = [schema, `
-- Datos de demostración. Fechas relativas a la restauración; horas en UTC.
BEGIN TRANSACTION;
DECLARE @Now datetime2 = SYSUTCDATETIME();
DECLARE @Today date = CONVERT(date, @Now);
SET IDENTITY_INSERT [Users] ON;
INSERT INTO [Users] ([Id], [Name], [LastName], [Email], [Nickname], [PasswordHash], [BirthDate], [Role], [Elo], [IsDeleted]) VALUES`];
const users = [
  [1, 'Admin', 'admin', 'AdminFarmeORT', 'Administrator', 'AdminPassword#123'],
  [2, 'Organizador', 'organizador', 'OrganizaFarmeORT', 'Organizer', 'OrganizerPassword#123'],
  [3, 'Organizadora', 'organizador2', 'OrganizaDos', 'Organizer', 'OrganizerPassword#123'],
  ...Array.from({ length: 8 }, (_, i) => [i + 4, `Jugador${i + 1}`, `jugador${i + 1}`, `Jugador${i + 1}`, 'Player', 'PlayerPassword#123'])
];
sql.push(users.map(([id, name, email, nickname, role, password]) =>
  `(${id}, N'${name}', N'${role === 'Player' ? 'Prueba' : 'FarmeORT'}', N'${email}@farmeort.local', N'${nickname}', N'${hash(password)}', '19900101', N'${role}', ${id === 4 || id === 6 ? 1216 : id === 5 || id === 7 ? 1184 : 1200}, 0)`
).join(',\n') + ';');
sql.push(`SET IDENTITY_INSERT [Users] OFF;
SET IDENTITY_INSERT [Skills] ON;
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES
(1, N'AURA01', N'Saludo de aura', N'Gesto de apertura para presentar el aura.', N'Gestual', 1, 1),
(2, N'AURA02', N'Grito de poder', N'Proyección vocal controlada para la batalla.', N'Vocal', 2, 1),
(3, N'AURA03', N'Paso orbital', N'Secuencia de baile circular con cierre firme.', N'Baile', 3, 1),
(4, N'AURA04', N'Meme legendario', N'Interpretación expresiva de un meme original.', N'Meme', 4, 1),
(5, N'AURA05', N'Eco antiguo', N'Skill retirada del catálogo activo de prueba.', N'Vocal', 2, 0),
(6, N'AURA06', N'Giro antiguo', N'Skill retirada del catálogo activo de prueba.', N'Baile', 3, 0);
SET IDENTITY_INSERT [Skills] OFF;
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [Level], [DeclarationDate])
SELECT u.Id, s.Id, s.Id + 1, DATEADD(day, -55, @Today)
FROM [Users] u CROSS JOIN [Skills] s WHERE u.Role = N'Player' AND s.IsActive = 1;

SET IDENTITY_INSERT [Tournaments] ON;
INSERT INTO [Tournaments] ([Id], [Name], [Code], [Description], [StartDate], [EndDate], [Status], [OrganizerId], [Capacity], [RequiredSkillIds], [ChampionId], [EloRuleId]) VALUES
(1, N'Copa abierta de prueba', N'COPA01', N'Torneo abierto con ocho plazas ocupadas y dos skills obligatorias.', DATEADD(day, 7, @Today), DATEADD(day, 14, @Today), N'Open', 2, 8, N'[1,2]', NULL, 1),
(2, N'Copa en curso de prueba', N'COPA02', N'Primera ronda jugada con dos fallos y dos batallas en arbitraje.', DATEADD(day, -1, @Today), DATEADD(day, 7, @Today), N'InProgress', 3, 8, N'[1,2]', NULL, 1);
SET IDENTITY_INSERT [Tournaments] OFF;
SET IDENTITY_INSERT [Registrations] ON;
INSERT INTO [Registrations] ([Id], [PlayerId], [Status], [TournamentId], [RegisteredAt])
SELECT Id - 3, Id, N'Accepted', 1, DATEADD(day, -3, @Now) FROM [Users] WHERE Role = N'Player';
INSERT INTO [Registrations] ([Id], [PlayerId], [Status], [TournamentId], [RegisteredAt])
SELECT Id + 5, Id, CASE WHEN Id IN (5,7) THEN N'Eliminated' ELSE N'Accepted' END, 2, DATEADD(day, -3, @Now)
FROM [Users] WHERE Role = N'Player';
SET IDENTITY_INSERT [Registrations] OFF;
SET IDENTITY_INSERT [Rounds] ON;
INSERT INTO [Rounds] ([Id], [Number], [TournamentId]) VALUES (1, 1, 2);
SET IDENTITY_INSERT [Rounds] OFF;
SET IDENTITY_INSERT [Battles] ON;
INSERT INTO [Battles] ([Id], [Status], [WinnerParticipantId], [VerdictComment], [FinishedAt], [RoundId]) VALUES
(1, N'Finished', NULL, N'Victoria por precisión y ejecución de las skills obligatorias.', DATEADD(hour, -1, @Now), 1),
(2, N'Finished', NULL, N'Victoria por creatividad y consistencia durante los cuatro turnos.', DATEADD(hour, -1, @Now), 1),
(3, N'InArbitration', NULL, NULL, NULL, 1),
(4, N'InArbitration', NULL, NULL, NULL, 1);
SET IDENTITY_INSERT [Battles] OFF;
SET IDENTITY_INSERT [BattleParticipants] ON;
INSERT INTO [BattleParticipants] ([Id], [RegistrationId], [PlaysFirst], [EloBefore], [EloAfter], [BattleId]) VALUES
(1,9,1,1200,1216,1), (2,10,0,1200,1184,1),
(3,11,1,1200,1216,2), (4,12,0,1200,1184,2),
(5,13,1,1200,NULL,3), (6,14,0,1200,NULL,3),
(7,15,1,1200,NULL,4), (8,16,0,1200,NULL,4);
SET IDENTITY_INSERT [BattleParticipants] OFF;
UPDATE [Battles] SET [WinnerParticipantId] = 1 WHERE Id = 1;
UPDATE [Battles] SET [WinnerParticipantId] = 3 WHERE Id = 2;
INSERT INTO [BattleTurns] ([Number], [PlayerId], [SkillId], [BattleId], [CastAt])
SELECT n.Number, 4 + (b.Id - 1) * 2 + (n.Number - 1) % 2,
       (n.Number + 1) / 2, b.Id, DATEADD(minute, -120 + n.Number, @Now)
FROM [Battles] b CROSS JOIN (VALUES (1),(2),(3),(4),(5),(6),(7),(8)) n(Number);
`, ob2Seed(), `COMMIT;
GO
`);
fs.writeFileSync(path.join(__dirname, 'FarmeORT-datos.sql'), sql.join('\n'));

// Ob2 (OD2-144): reglas Competitivo y Exhibición, un torneo por estado, turnos para el indicador y auditoría.
// EF vuelve a validar cada fila al leerla, así que todas respetan las reglas del dominio y de los servicios.
function ob2Seed() {
  const at = (days, hours = 0) => `DATEADD(minute, ${Math.round((days * 24 + hours) * 60)}, @Now)`;
  const text = (value) => (value == null ? 'NULL' : `N'${value.replace(/'/g, "''")}'`);
  const skillCodes = [null, 'AURA01', 'AURA02', 'AURA03', 'AURA04', 'AURA05', 'AURA06'];
  const kFactors = { 1: 32, 2: 40, 3: 0 };
  const eloAfterCopa02 = { 4: 1216, 5: 1184, 6: 1216, 7: 1184 }; // el resto sigue en 1200
  const nicknames = { 1: 'AdminFarmeORT', 2: 'OrganizaFarmeORT', 3: 'OrganizaDos' };
  const reason = 'Corte de luz en la sede; se retoma cuando vuelva la energía'; // sin punto: la auditoría agrega uno
  // Días relativos a la restauración. COPA01 y COPA02 ya están arriba: acá solo suman su auditoría.
  const tournaments = [
    { id: 1, code: 'COPA01', created: -6, start: 7, status: 'Open', organizer: 2, required: [1, 2] },
    { id: 2, code: 'COPA02', created: -7, start: -1, status: 'InProgress', organizer: 3, required: [1, 2] },
    { id: 3, code: 'COPA03', name: 'Liga competitiva de prueba', description: 'En curso con la regla Competitivo (K = 40) y AURA03 obligatoria.',
      created: -10, start: -2, end: 5, status: 'InProgress', organizer: 2, rule: 2, required: [3], players: [4, 5, 6, 7] },
    { id: 4, code: 'COPA04', name: 'Copa de turnos de prueba', description: 'En curso con dos skills obligatorias y una batalla a medio jugar.',
      created: -9, start: -1, end: 6, status: 'InProgress', organizer: 3, rule: 1, required: [1, 4], players: [4, 5, 6, 7] },
    { id: 5, code: 'COPA05', name: 'Copa suspendida de prueba', description: 'Suspendida durante la primera ronda por un problema en la sede.',
      created: -8, start: -3, end: 4, status: 'Suspended', organizer: 2, rule: 1, required: [], players: [4, 5, 6, 7], reason,
      extra: [[-1, 0, `Se cambió el estado del torneo: En curso → Suspendido. Motivo: ${reason}.`, 2]] },
    { id: 6, code: 'COPA06', name: 'Exhibición finalizada de prueba', description: 'Finalizada con la regla Exhibición (K = 0): no movió el ELO de nadie.',
      created: -40, start: -30, end: -25, status: 'Finished', organizer: 3, rule: 3, required: [], players: [8, 9, 10, 11], champion: 8,
      extra: [[-27, 0, 'Se cambió el estado del torneo: En curso → Finalizado.', 3]] },
    { id: 7, code: 'COPA07', name: 'Copa cancelada de prueba', description: 'Cancelada por el Administrador durante la primera ronda.',
      created: -12, start: -5, end: 2, status: 'Cancelled', organizer: 2, rule: 2, required: [2], players: [8, 9, 10, 11],
      extra: [[-11, 0, "Se modificó el torneo: Regla ELO: 'Estándar (#1)' → 'Competitivo (#2)'.", 1],
        [-4, 0, 'Se cambió el estado del torneo: En curso → Cancelado.', 1]] },
  ];
  const full = [1, 1, 2, 2, 3, 3, 4, 4];
  // Turnos impares de quien abre. Tras ellos le toca a: 5 jugador1, 6 jugador4, 7 jugador1, 8 jugador2;
  // la 9 sería de jugador1, pero COPA05 está Suspendido y el indicador no la muestra.
  const battles = [
    { id: 5, tournament: 3, round: 1, first: 4, second: 5, status: 'Pending', turns: [3, 3] },
    { id: 6, tournament: 3, round: 1, first: 6, second: 7, status: 'Pending', turns: [1] },
    { id: 7, tournament: 4, round: 1, first: 4, second: 6, status: 'Pending', turns: [] },
    { id: 8, tournament: 4, round: 1, first: 7, second: 5, status: 'Pending', turns: [4, 1, 1] },
    { id: 9, tournament: 5, round: 1, first: 4, second: 7, status: 'Pending', turns: [] },
    { id: 10, tournament: 5, round: 1, first: 5, second: 6, status: 'Pending', turns: [2, 2] },
    // Con K = 0 el ranking de COPA06 desempata por ID: 8 campeón, 9 finalista, 10 y 11 eliminados en la ronda 1.
    { id: 11, tournament: 6, round: 1, first: 8, second: 10, status: 'Finished', turns: full, winner: 8, comment: 'Mejor control del aura en los cuatro turnos.' },
    { id: 12, tournament: 6, round: 1, first: 11, second: 9, status: 'Finished', turns: full, winner: 9, comment: 'Remontada con el meme legendario en el último turno.' },
    { id: 13, tournament: 6, round: 2, first: 9, second: 8, status: 'Finished', turns: full, winner: 8, comment: 'Final pareja, definida por la ejecución del paso orbital.' },
    { id: 14, tournament: 7, round: 1, first: 8, second: 9, status: 'Cancelled', turns: [2, 2] },
    { id: 15, tournament: 7, round: 1, first: 10, second: 11, status: 'Cancelled', turns: [] },
  ];

  const seeded = tournaments.filter((t) => t.players);
  const registrationIds = {};
  let registrationId = 16;
  const registrations = seeded.flatMap((t) => t.players.map((player) => {
    registrationIds[`${t.id}-${player}`] = ++registrationId;
    const status = t.status === 'Cancelled' ? 'Cancelled'
      : t.status === 'Finished' && player !== t.champion ? 'Eliminated' : 'Accepted';
    return `(${registrationId}, ${player}, N'${status}', ${t.id}, ${at(t.start - 1)})`;
  }));

  const roundIds = {};
  const rounds = [];
  const battleRows = [];
  const participants = [];
  const winners = [];
  const turns = [];
  let participantId = 8;
  for (const b of battles) {
    const t = seeded.find((candidate) => candidate.id === b.tournament);
    if (b.status === 'Finished' && kFactors[t.rule] !== 0) {
      throw new Error(`La batalla ${b.id} movería el ELO: solo se siembran fallos con K = 0.`);
    }
    const roundKey = `${t.id}-${b.round}`;
    if (!roundIds[roundKey]) {
      roundIds[roundKey] = rounds.length + 2;
      rounds.push(`(${roundIds[roundKey]}, ${b.round}, ${t.id})`);
    }
    const roundDay = t.start + (b.round - 1) * 2; // la ronda se genera una hora después del inicio de ese día
    battleRows.push(`(${b.id}, N'${b.status}', NULL, ${text(b.comment)}, ${b.status === 'Finished' ? at(roundDay, 3) : 'NULL'}, ${roundIds[roundKey]})`);
    for (const [player, playsFirst] of [[b.first, 1], [b.second, 0]]) {
      const elo = eloAfterCopa02[player] ?? 1200;
      participants.push(`(${++participantId}, ${registrationIds[`${t.id}-${player}`]}, ${playsFirst}, ${elo}, ${b.status === 'Finished' ? elo : 'NULL'}, ${b.id})`);
      if (player === b.winner) winners.push(`UPDATE [Battles] SET [WinnerParticipantId] = ${participantId} WHERE [Id] = ${b.id};`);
    }
    b.turns.forEach((skill, i) => turns.push(`(${i + 1}, ${i % 2 === 0 ? b.first : b.second}, ${skill}, ${b.id}, ${at(roundDay, 1 + (i + 1) / 6)})`));
  }

  const audits = [
    ...[1, 2, 3, 4, 5, 6].map((id) => [-60, id / 60, 'Skill', id, `Se creó la skill '${skillCodes[id]}'.`, 1]),
    [-50, 0, 'Skill', 4, "Se modificó la skill: Dificultad: '3' → '4'.", 1],
    [-45, 0, 'Skill', 5, 'Se cambió el estado de la skill: Activa → Inactiva.', 1],
    [-45, 0.1, 'Skill', 6, 'Se cambió el estado de la skill: Activa → Inactiva.', 1],
  ];
  for (const t of tournaments) {
    audits.push([t.created, 0, 'Tournament', t.id, `Se creó el torneo '${t.code}'.`, 1]);
    if (t.required.length) {
      audits.push([t.created, 12, 'Tournament', t.id, `Se modificaron las skills obligatorias: ninguna → ${t.required.map((id) => skillCodes[id]).join(', ')}.`, t.organizer]);
    }
    if (t.status !== 'Open') audits.push([t.start, 1, 'Tournament', t.id, 'Se cambió el estado del torneo: Abierto → En curso.', t.organizer]);
    for (const [days, hours, description, user] of t.extra ?? []) audits.push([days, hours, 'Tournament', t.id, description, user]);
  }
  audits.sort((a, b) => a[0] * 24 + a[1] - (b[0] * 24 + b[1]));

  return `-- Ob2 (OD2-144). La regla 1, Estándar, la carga la migración AddEloRules.
SET IDENTITY_INSERT [EloRules] ON;
INSERT INTO [EloRules] ([Id], [Name], [KFactor]) VALUES (2, N'Competitivo', 40), (3, N'Exhibición', 0);
SET IDENTITY_INSERT [EloRules] OFF;
SET IDENTITY_INSERT [Tournaments] ON;
INSERT INTO [Tournaments] ([Id], [Name], [Code], [Description], [StartDate], [EndDate], [Status], [OrganizerId], [Capacity], [RequiredSkillIds], [ChampionId], [EloRuleId], [SuspensionReason]) VALUES
${seeded.map((t) => `(${t.id}, ${text(t.name)}, ${text(t.code)}, ${text(t.description)}, DATEADD(day, ${t.start}, @Today), DATEADD(day, ${t.end}, @Today), N'${t.status}', ${t.organizer}, ${t.players.length}, N'${JSON.stringify(t.required)}', ${t.champion ?? 'NULL'}, ${t.rule}, ${text(t.reason)})`).join(',\n')};
SET IDENTITY_INSERT [Tournaments] OFF;
SET IDENTITY_INSERT [Registrations] ON;
INSERT INTO [Registrations] ([Id], [PlayerId], [Status], [TournamentId], [RegisteredAt]) VALUES
${registrations.join(',\n')};
SET IDENTITY_INSERT [Registrations] OFF;
SET IDENTITY_INSERT [Rounds] ON;
INSERT INTO [Rounds] ([Id], [Number], [TournamentId]) VALUES ${rounds.join(', ')};
SET IDENTITY_INSERT [Rounds] OFF;
SET IDENTITY_INSERT [Battles] ON;
INSERT INTO [Battles] ([Id], [Status], [WinnerParticipantId], [VerdictComment], [FinishedAt], [RoundId]) VALUES
${battleRows.join(',\n')};
SET IDENTITY_INSERT [Battles] OFF;
SET IDENTITY_INSERT [BattleParticipants] ON;
INSERT INTO [BattleParticipants] ([Id], [RegistrationId], [PlaysFirst], [EloBefore], [EloAfter], [BattleId]) VALUES
${participants.join(',\n')};
SET IDENTITY_INSERT [BattleParticipants] OFF;
${winners.join('\n')}
INSERT INTO [BattleTurns] ([Number], [PlayerId], [SkillId], [BattleId], [CastAt]) VALUES
${turns.join(',\n')};
INSERT INTO [AuditLogs] ([OccurredAt], [EntityType], [EntityId], [Description], [ResponsibleUserId], [ResponsibleUser]) VALUES
${audits.map(([days, hours, type, id, description, user]) => `(${at(days, hours)}, N'${type}', ${id}, ${text(description)}, ${user}, N'${nicknames[user]}')`).join(',\n')};
`;
}
console.log('Generados FarmeORT-vacia.sql y FarmeORT-datos.sql.');
