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

const header = `-- OD2-45. Base NUEVA; no ejecutar ambos scripts sobre la misma base.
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
SELECT u.Id, s.Id, s.Id + 1, DATEADD(day, -10, @Today)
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
COMMIT;
GO
`);
fs.writeFileSync(path.join(__dirname, 'FarmeORT-datos.sql'), sql.join('\n'));
console.log('Generados FarmeORT-vacia.sql y FarmeORT-datos.sql.');
