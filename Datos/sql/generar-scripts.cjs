// Ejecutar desde cualquier directorio: node Datos/sql/generar-scripts.cjs
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { spawnSync } = require('node:child_process');

// El seed se arma primero: si alguna regla no se cumple, falla antes de tocar los scripts.
const seed = demoSeed();

const schemaPath = path.join(__dirname, 'FarmeORT-vacia.sql');
const result = spawnSync('dotnet', ['ef', 'migrations', 'script',
  '--project', 'src/FarmeORT.DataAccess', '--startup-project', 'src/FarmeORT.WebApi',
  '--output', schemaPath], { cwd: path.resolve(__dirname, '..', '..'), stdio: 'inherit' });
if (result.status !== 0) process.exit(result.status || 1);

const header = `-- OD2-45, OD2-144, OD2-147. Base NUEVA; no ejecutar ambos scripts sobre la misma base.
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
const schema = '﻿' + header + fs.readFileSync(schemaPath, 'utf8').replace(/^﻿/, '').trimEnd() + '\n';
fs.writeFileSync(schemaPath, schema);
fs.writeFileSync(path.join(__dirname, 'FarmeORT-datos.sql'), `${schema}\n${seed}COMMIT;\nGO\n`);
console.log('Generados FarmeORT-vacia.sql y FarmeORT-datos.sql.');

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

// OD2-147: datos de la demo al cliente (docs/guion-demo.md). Nombres creíbles, un torneo por cada situación del guion
// y un ELO que sale de jugar la historia con la misma fórmula y el mismo emparejamiento que la API.
// Días relativos a la restauración (@Now, UTC). EF vuelve a validar cada fila al leerla, así que todo respeta el dominio;
// las reglas de las batallas (repertorio, sin repetir, obligatorias, turnos) se comprueban acá al generar.
function demoSeed() {
  const passwords = { Administrator: 'AdminPassword#123', Organizer: 'OrganizerPassword#123', Player: 'PlayerPassword#123' };
  const player = (id, email, name, lastName, nickname, birth, skills) =>
    ({ id, email: `${email}@farmeort.local`, name, lastName, nickname, birth, role: 'Player', skills });
  // admin@ y organizador@ son los que AdministratorBootstrap crea si faltan: se conservan para que no se dupliquen.
  // Los jugadores 8 a 11 tienen las skills 1 a 4: los usa la carpeta "Demo video" de Postman.
  const users = [
    { id: 1, email: 'admin@farmeort.local', name: 'Lucía', lastName: 'Herrera', nickname: 'LuciaHerrera', birth: '1988-04-12', role: 'Administrator' },
    { id: 2, email: 'organizador@farmeort.local', name: 'Martín', lastName: 'Pereira', nickname: 'MartinPereira', birth: '1990-09-03', role: 'Organizer' },
    { id: 3, email: 'sofia@farmeort.local', name: 'Sofía', lastName: 'Méndez', nickname: 'SofiMendez', birth: '1993-01-27', role: 'Organizer' },
    // Repertorio: { skill: nivel de dominio }.
    player(4, 'valentina', 'Valentina', 'Suárez', 'ValeAura', '2001-03-14', { 1: 5, 2: 4, 3: 4, 4: 3, 7: 5, 9: 3, 10: 2, 13: 4 }),
    player(5, 'joaquin', 'Joaquín', 'Rodríguez', 'JoacoFlow', '1999-07-22', { 1: 4, 2: 3, 3: 5, 4: 2, 5: 3, 8: 4, 12: 3 }),
    player(6, 'camila', 'Camila', 'Silva', 'CamiStare', '2003-11-05', { 1: 3, 2: 5, 4: 4, 7: 3, 10: 4, 13: 5 }),
    player(7, 'santiago', 'Santiago', 'Pérez', 'SantiSixSeven', '2000-01-30', { 1: 5, 2: 3, 3: 2, 4: 3, 7: 4, 11: 3 }),
    player(8, 'florencia', 'Florencia', 'Gómez', 'FlorTralalero', '2002-05-18', { 1: 3, 2: 4, 3: 5, 4: 3, 5: 2, 9: 4, 11: 5 }),
    player(9, 'mateo', 'Mateo', 'Martínez', 'MateoBeat', '2004-09-09', { 1: 4, 2: 2, 3: 3, 4: 5, 8: 5, 12: 4 }),
    player(10, 'agustina', 'Agustina', 'López', 'AguMoonwalk', '1998-12-02', { 1: 2, 2: 4, 3: 3, 4: 5, 7: 4, 10: 3, 13: 2 }),
    player(11, 'nicolas', 'Nicolás', 'Fernández', 'NicoGriddy', '2005-04-27', { 1: 4, 2: 3, 3: 2, 4: 4, 7: 5, 11: 2 }),
    player(12, 'martina', 'Martina', 'Díaz', 'MartuVibes', '2006-08-15', { 1: 3, 2: 5, 3: 4, 9: 5, 10: 2, 13: 3 }),
    player(13, 'facundo', 'Facundo', 'Sosa', 'FacuBeatbox', '1997-02-11', { 1: 2, 2: 2, 3: 3, 4: 3, 8: 5, 12: 5 }),
    player(14, 'julieta', 'Julieta', 'Castro', 'JuliChill', '2003-06-03', { 1: 4, 2: 4, 3: 3, 9: 2, 10: 5, 13: 4 }),
    player(15, 'diego', 'Diego', 'Núñez', 'DiegoRayo', '2001-10-19', { 1: 5, 2: 4, 4: 2, 7: 3, 8: 3, 11: 4 }),
    player(16, 'lucas', 'Lucas', 'Ramírez', 'LucasCroco', '2007-03-08', { 1: 3, 2: 3, 3: 4, 4: 3, 11: 5, 12: 2 }),
    player(17, 'paula', 'Paula', 'Acosta', 'PauGroove', '2000-12-24', { 1: 4, 2: 5, 3: 2, 4: 4, 7: 4, 9: 3 }),
    // Sin torneos ni batallas: el Administrador lo puede eliminar en la demo.
    player(18, 'bruno', 'Bruno', 'Cabrera', 'BrunoCabrera', '2002-02-02', { 1: 2, 3: 3, 10: 2 }),
  ];
  // Las skills 1 a 4 activas y 5 y 6 inactivas: los IDs los usa la colección de Postman. Las 11 a 13 entraron por el importador JSON.
  const skills = [
    [1, 'SIXSEVEN', 'Six-Seven', 'Gestual', 2, 'Las dos manos suben y bajan alternadas, como una balanza, mientras se dice «six-seven» con total seriedad.'],
    [2, 'AURASTARE', 'Aura Farming Stare', 'Gestual', 3, 'Mirada fija y serena al horizonte, sin pestañear, mientras el viento (real o imaginario) mueve el pelo.'],
    [3, 'TRALALERO', 'Tralalero Tralala', 'Vocal', 2, 'Canto rítmico del meme del tiburón con zapatillas, respetando el tono y las pausas del audio original.'],
    [4, 'MOONWALK', 'Moonwalk', 'Baile', 4, 'Deslizamiento hacia atrás que simula caminar hacia adelante. El paso clásico que nunca pasa de moda.'],
    [5, 'HARLEMSHAKE', 'Harlem Shake', 'Baile', 3, 'Baile grupal de 2013. Se retiró del catálogo porque ya no se usa en torneos; los repertorios que lo tenían lo conservan.', false],
    [6, 'DABBING', 'Dab', 'Gestual', 1, 'Esconder la cara en el codo con el otro brazo extendido. Se retiró por ser tan común que dejó de sumar aura.', false],
    [7, 'GRIDDY', 'Griddy', 'Baile', 3, 'Pasos cortos de talón con los brazos balanceándose y las manos formando anteojos. Ideal para festejar.'],
    [8, 'BEATBOX', 'Beatbox de batalla', 'Vocal', 5, 'Base rítmica hecha solo con la boca: bombo, caja y platillos, sin perder el tempo durante todo el turno.'],
    [9, 'RICKROLL', 'Rickroll', 'Meme', 2, 'Cantar el estribillo de «Never Gonna Give You Up» justo cuando el rival menos lo espera.'],
    [10, 'CHILLGUY', 'Chill Guy', 'Meme', 1, 'Manos en los bolsillos, sonrisa tranquila y cero apuro. Transmitir calma absoluta frente a la presión.'],
    [11, 'BOMBARDIRO', 'Bombardiro Crocodilo', 'Meme', 3, 'Narración dramática del cocodrilo bombardero, con efectos de sonido y gestos de vuelo incluidos.', true, 'JSON'],
    [12, 'TUNGSAHUR', 'Tung Tung Sahur', 'Vocal', 3, 'Golpes rítmicos de «tung tung tung» que suben de intensidad hasta el grito final de «sahur».', true, 'JSON'],
    [13, 'MEWING', 'Mewing', 'Gestual', 1, 'Mandíbula marcada y lengua contra el paladar, de perfil a la cámara. Poco movimiento, mucha presencia.', true, 'JSON'],
  ].map(([id, code, name, category, difficulty, description, active = true, importer]) =>
    ({ id, code, name, category, difficulty, description, active, importer }));
  // La regla 1, Estándar, la carga la migración AddEloRules.
  const rules = { 1: { name: 'Estándar', k: 32 }, 2: { name: 'Competitivo', k: 40 }, 3: { name: 'Exhibición', k: 0 } };
  const verdicts = [
    'Ganó por control total del aura: las cuatro skills salieron limpias y la obligatoria llegó en el momento justo.',
    'Remontada en los dos últimos turnos; el jurado destacó la presencia escénica del cierre.',
    'Batalla muy pareja. La definió la precisión de la ejecución, sin un solo tropiezo.',
    'Superioridad clara desde el primer turno: el rival nunca encontró el ritmo.',
    'El público pidió revancha, pero la seguridad en la skill obligatoria inclinó la balanza.',
    'Creatividad por encima de la dificultad: combinó memes y gestos con mucha naturalidad.',
    'Final de alto nivel. Se impuso por la calma con la que cerró cada uno de sus turnos.',
  ];

  // Torneos en orden de alta. Rondas: winners (todas sus batallas Finalizadas) o battles, cada una ubicada por uno
  // de sus jugadores (of). Los pares los arma el mismo emparejamiento de la API; cast = turnos ya lanzados,
  // own = skills de un jugador en orden, next = a quién le toca (se verifica).
  const tournaments = [
    { id: 1, code: 'GRANFINAL26', name: 'Gran Final de Aura 2026', organizer: 3, rule: 1, capacity: 8, required: [2],
      description: 'El torneo más convocante de la temporada: ocho jugadores, tres rondas y una final que se definió en el último turno.',
      created: -60, start: -40, end: -38, status: 'Finished', players: [4, 5, 6, 7, 8, 9, 10, 11],
      rounds: [{ day: -40, winners: [11, 10, 6, 7] }, { day: -39, winners: [6, 10] }, { day: -38, winners: [6] }] },
    { id: 2, code: 'SOLIDARIA26', name: 'Exhibición Solidaria', organizer: 2, rule: 3, capacity: 4, required: [],
      description: 'Exhibición a beneficio con la regla Exhibición (K = 0): se juega por la causa y los resultados no mueven el ELO.',
      created: -35, start: -25, end: -24, status: 'Finished', players: [12, 13, 14, 16],
      rounds: [{ day: -25, winners: [12, 14] }, { day: -24, winners: [14] }] },
    { id: 3, code: 'COSTAAZUL', name: 'Copa Costa Azul', organizer: 2, rule: 2, ruleChange: { day: -19, from: 1 }, capacity: 4, required: [3],
      description: 'Edición en la costa con la regla Competitivo. Se canceló en la primera ronda porque la sede no pudo garantizar el evento.',
      created: -20, start: -12, end: -10, status: 'Cancelled', cancelled: -11, players: [12, 13, 16, 17],
      rounds: [{ day: -12, battles: [{ of: 12, cast: 2 }, { of: 13, cast: 0 }] }] },
    { id: 4, code: 'COPADELSUR', name: 'Copa del Sur', organizer: 2, rule: 1, capacity: 4, required: [],
      description: 'Torneo regional de cuatro jugadores. Quedó en pausa por un problema en la sede y se reanuda en cuanto se resuelva.',
      created: -14, start: -6, end: 2, status: 'Suspended', suspended: -5,
      reason: 'Corte de luz en la sede; se retoma cuando vuelva la energía', players: [4, 9, 13, 16],
      rounds: [{ day: -6, battles: [{ of: 4, cast: 1, next: 4 }, { of: 13, cast: 2, next: 13 }] }] },
    { id: 5, code: 'DESAFIO26', name: 'Desafío de Campeones', organizer: 2, rule: 2, capacity: 4, required: [4],
      description: 'Cuatro jugadores con experiencia y la regla Competitivo (K = 40): cada victoria pesa más en el ranking.',
      created: -12, start: -4, end: 3, status: 'InProgress', players: [7, 8, 9, 10],
      rounds: [{ day: -4, winners: [10, 8] }, { day: -2, battles: [{ of: 10, cast: 8 }] }] },
    { id: 6, code: 'LIGAJUEVES', name: 'Liga de los Jueves', organizer: 2, rule: 1, capacity: 4, required: [1, 2],
      description: 'Liga semanal del club. Dos skills obligatorias para que todos muestren lo básico del aura.',
      created: -10, start: -3, end: 4, status: 'InProgress', players: [4, 12, 14, 16],
      // A ValeAura le quedan dos turnos y las dos obligatorias: solo puede lanzar obligatorias.
      rounds: [{ day: -3, battles: [{ of: 4, cast: 5, own: { 4: [7, 3] }, next: 4 }, { of: 14, cast: 2, next: 14 }] }] },
    { id: 7, code: 'ANIVERSARIO', name: 'Torneo Aniversario FarmeORT', organizer: 2, rule: 1, capacity: 8, required: [1],
      description: 'Celebramos un año de FarmeORT con ocho jugadores y Six-Seven como skill obligatoria en todas las batallas.',
      created: -9, start: -1, end: 6, status: 'InProgress', players: [4, 5, 6, 11, 15, 17, 12, 14],
      // A ValeAura le toca el octavo y último turno: al lanzar, la batalla pasa a En arbitraje.
      rounds: [{ day: -1, battles: [{ of: 6, winner: 6 }, { of: 15, winner: 15 }, { of: 12, cast: 8 },
        { of: 4, cast: 7, own: { 4: [7, 2, 1] }, next: 4 }] }] },
    { id: 8, code: 'TALENTOS26', name: 'Copa Nuevos Talentos', organizer: 2, rule: 1, capacity: 8, required: [1, 2],
      description: 'Pensada para quienes recién empiezan: cupo de ocho jugadores y las dos skills básicas como obligatorias.',
      created: -6, start: 5, end: 8, status: 'Open', players: [5, 6, 7, 9, 10, 15, 17] },
    { id: 9, code: 'NOCTURNA26', name: 'Liga Nocturna', organizer: 2, rule: 1, capacity: 8, required: [],
      description: 'Batallas después de hora para quienes farmean aura de noche. Cupo de ocho e inscripciones abiertas.',
      created: -5, start: 7, end: 10, status: 'Open', players: [4, 12, 13, 14, 16] },
    { id: 10, code: 'RELAMPAGO', name: 'Copa Relámpago', organizer: 3, rule: 2, capacity: 4, required: [],
      description: 'Formato corto de cuatro jugadores que se juega en una sola tarde. El cupo ya está completo.',
      created: -4, start: 3, end: 4, status: 'Open', players: [8, 11, 15, 17] },
  ];

  const userById = new Map(users.map((u) => [u.id, u]));
  const skillById = new Map(skills.map((s) => [s.id, s]));
  const check = (condition, message) => { if (!condition) throw new Error(message); };
  const nick = (id) => userById.get(id).nickname;
  const elo = new Map(users.filter((u) => u.role === 'Player').map((u) => [u.id, 1200]));
  // Igual que StandardEloCalculator: redondeo al entero más cercano (Math.round = AwayFromZero en positivos) y piso de 100.
  const rating = (own, rival, k, score) => Math.max(100, Math.round(own + k * (score - 1 / (1 + 10 ** ((rival - own) / 400)))));

  for (const u of users.filter((u) => u.role === 'Player')) {
    for (const id of Object.keys(u.skills)) check(skillById.has(Number(id)), `${u.nickname}: la skill ${id} no existe.`);
  }
  const registrations = [];
  for (const t of tournaments) {
    check(t.players.length <= t.capacity && (t.status === 'Open' || t.players.length === t.capacity), `${t.code}: cupo.`);
    check(t.required.length <= 2 && t.required.every((id) => skillById.get(id).active), `${t.code}: obligatorias.`);
    t.players.forEach((playerId, index) => {
      const p = userById.get(playerId);
      check(t.required.every((id) => id in p.skills), `${t.code}: ${p.nickname} no declaró las obligatorias.`);
      const from = t.created + 1;
      const until = Math.min(t.start - 1, -1);
      registrations.push({ id: registrations.length + 1, tournament: t, player: playerId,
        status: t.status === 'Cancelled' ? 'Cancelled' : 'Accepted', at: from + ((until - from) * index) / t.players.length });
    });
  }

  // Las 4 skills de un jugador en la batalla: las obligatorias y sus mejores activas. Cualquier orden que las incluya cumple 1.8.
  const plannedSkills = (t, playerId, battleId) => {
    const repertoire = userById.get(playerId).skills;
    const others = Object.keys(repertoire).map(Number)
      .filter((id) => !t.required.includes(id) && skillById.get(id).active)
      .sort((a, b) => repertoire[b] - repertoire[a] || a - b);
    const four = [...t.required, ...others].slice(0, 4);
    check(four.length === 4, `${t.code}: ${nick(playerId)} no tiene 4 skills para batallar.`);
    const shift = battleId % 4;
    return [...four.slice(shift), ...four.slice(0, shift)];
  };
  // Las mismas reglas que Battle.Cast: repertorio, sin repetir y obligatorias pendientes.
  const checkCast = (t, playerId, skillId, previous) => {
    const own = previous.filter((turn) => turn.player === playerId).map((turn) => turn.skill);
    const pending = t.required.filter((id) => !own.includes(id));
    check(skillId in userById.get(playerId).skills, `${t.code}: ${nick(playerId)} no declaró la skill ${skillId}.`);
    check(!own.includes(skillId), `${t.code}: ${nick(playerId)} repite la skill ${skillId}.`);
    check(pending.length < 4 - own.length || pending.includes(skillId), `${t.code}: ${nick(playerId)} debía lanzar una obligatoria.`);
  };

  const rounds = [];
  const battles = [];
  const participants = [];
  // Se juegan en orden de fecha: el ELO de cada ronda ya incluye lo que pasó en los otros torneos.
  const schedule = tournaments.flatMap((t) => (t.rounds ?? []).map((r, index) => ({ ...r, t, number: index + 1 })))
    .sort((a, b) => a.day - b.day || a.t.id - b.t.id);
  for (const round of schedule) {
    const { t, day } = round;
    const roundId = rounds.length + 1;
    rounds.push({ id: roundId, number: round.number, tournament: t.id });
    // EloPairingStrategy: ELO descendente, desempate por ID; el primero contra el último. Abre el de mayor ELO.
    const alive = registrations.filter((r) => r.tournament === t && r.status !== 'Eliminated')
      .sort((a, b) => elo.get(b.player) - elo.get(a.player) || a.player - b.player);
    const pairs = alive.slice(0, alive.length / 2).map((first, index) => [first, alive[alive.length - 1 - index]]);
    const specs = round.winners ? round.winners.map((winner) => ({ of: winner, winner })) : round.battles;
    check(specs.length === pairs.length, `${t.code} ronda ${round.number}: hay ${pairs.length} batallas.`);
    pairs.forEach(([first, second], index) => {
      const spec = specs.find((s) => s.of === first.player || s.of === second.player);
      check(spec, `${t.code} ronda ${round.number}: falta la batalla ${nick(first.player)} contra ${nick(second.player)}.`);
      const battleId = battles.length + 1;
      const cast = spec.winner ? 8 : spec.cast;
      const planned = { [first.player]: plannedSkills(t, first.player, battleId), [second.player]: plannedSkills(t, second.player, battleId) };
      Object.assign(planned, spec.own);
      const turns = [];
      for (let i = 0; i < cast; i++) {
        const playerId = (i % 2 === 0 ? first : second).player;
        const skillId = planned[playerId][Math.floor(i / 2)];
        check(skillId !== undefined, `${t.code}: faltan skills de ${nick(playerId)} en own.`);
        checkCast(t, playerId, skillId, turns);
        turns.push({ number: i + 1, player: playerId, skill: skillId, at: day + (1 + index * 0.5 + i / 6) / 24 });
      }
      const status = t.status === 'Cancelled' ? 'Cancelled' : spec.winner ? 'Finished' : cast === 8 ? 'InArbitration' : 'Pending';
      if (spec.next) {
        const next = (cast % 2 === 0 ? first : second).player;
        check(status === 'Pending' && next === spec.next, `${t.code}: el turno es de ${nick(next)}, no de ${nick(spec.next)}.`);
      }
      const battle = { id: battleId, round: roundId, status, turns, finishedAt: day + (3 + index * 0.25) / 24 };
      for (const r of [first, second]) {
        const before = elo.get(r.player);
        participants.push({ id: participants.length + 1, registration: r, battle, playsFirst: r === first, before });
      }
      if (status === 'Finished') {
        check([first.player, second.player].includes(spec.winner), `${t.code}: ${nick(spec.winner)} no juega esa batalla.`);
        const [winner, loser] = spec.winner === first.player ? [first, second] : [second, first];
        const k = rules[t.rule].k;
        const winnerElo = rating(elo.get(winner.player), elo.get(loser.player), k, 1);
        const loserElo = rating(elo.get(loser.player), elo.get(winner.player), k, 0);
        participants.at(winner === first ? -2 : -1).after = winnerElo;
        participants.at(loser === first ? -2 : -1).after = loserElo;
        battle.winner = participants.find((p) => p.battle === battle && p.registration === winner).id;
        battle.comment = spec.comment ?? verdicts[battleId % verdicts.length];
        elo.set(winner.player, winnerElo);
        elo.set(loser.player, loserElo);
        loser.status = 'Eliminated';
      }
      battles.push(battle);
    });
  }
  for (const t of tournaments.filter((t) => t.status === 'Finished')) {
    const survivors = registrations.filter((r) => r.tournament === t && r.status === 'Accepted');
    check(survivors.length === 1, `${t.code}: un torneo Finalizado tiene un solo sobreviviente.`);
    t.champion = survivors[0].player;
  }

  const audits = [];
  const log = (days, hours, type, id, description, user) => audits.push({ days, hours, type, id, description, user });
  for (const s of skills) {
    log(s.importer ? -90 : -120, s.id / 60, 'Skill', s.id,
      s.importer ? `Se importó la skill '${s.code}' con el importador '${s.importer}'.` : `Se creó la skill '${s.code}'.`, 1);
  }
  log(-110, 0, 'Skill', 4, "Se modificó la skill: Dificultad: '3' → '4'.", 1);
  log(-80, 0, 'Skill', 5, 'Se cambió el estado de la skill: Activa → Inactiva.', 1);
  log(-80, 0.1, 'Skill', 6, 'Se cambió el estado de la skill: Activa → Inactiva.', 1);
  const state = (from, to) => `Se cambió el estado del torneo: ${from} → ${to}.`;
  for (const t of tournaments) {
    log(t.created, 10, 'Tournament', t.id, `Se creó el torneo '${t.code}'.`, 1);
    if (t.ruleChange) {
      const from = t.ruleChange.from;
      log(t.ruleChange.day, 11, 'Tournament', t.id,
        `Se modificó el torneo: Regla ELO: '${rules[from].name} (#${from})' → '${rules[t.rule].name} (#${t.rule})'.`, 1);
    }
    if (t.required.length) {
      log(t.created + 1, 9, 'Tournament', t.id,
        `Se modificaron las skills obligatorias: ninguna → ${t.required.map((id) => skillById.get(id).code).join(', ')}.`, t.organizer);
    }
    if (t.status !== 'Open') log(t.start, 0.5, 'Tournament', t.id, state('Abierto', 'En curso'), t.organizer);
    // El motivo va sin punto final: la descripción lo agrega.
    if (t.suspended) log(t.suspended, 2, 'Tournament', t.id, `${state('En curso', 'Suspendido')} Motivo: ${t.reason}.`, t.organizer);
    if (t.status === 'Finished') log(t.end, 4, 'Tournament', t.id, state('En curso', 'Finalizado'), t.organizer);
    if (t.cancelled) log(t.cancelled, 2, 'Tournament', t.id, state('En curso', 'Cancelado'), 1);
  }
  audits.sort((a, b) => a.days * 24 + a.hours - (b.days * 24 + b.hours));
  const declarations = users.filter((u) => u.role === 'Player').flatMap((u) =>
    Object.entries(u.skills).map(([skill, level]) => ({ player: u.id, skill, level, day: -85 + (u.id % 4) })));
  printSummary();

  const at = (days, hours = 0) => `DATEADD(minute, ${Math.round((days * 24 + hours) * 60)}, @Now)`;
  const text = (value) => (value == null ? 'NULL' : `N'${String(value).replace(/'/g, "''")}'`);
  const rows = (items, row) => items.map(row).join(',\n') + ';';
  const identity = (table, columns, items, row) =>
    `SET IDENTITY_INSERT [${table}] ON;\nINSERT INTO [${table}] (${columns.map((c) => `[${c}]`).join(', ')}) VALUES\n${rows(items, row)}\nSET IDENTITY_INSERT [${table}] OFF;\n`;

  return `
-- Datos de la demo (OD2-147). Fechas relativas a la restauración; horas en UTC.
BEGIN TRANSACTION;
DECLARE @Now datetime2 = SYSUTCDATETIME();
DECLARE @Today date = CONVERT(date, @Now);
${identity('Users', ['Id', 'Name', 'LastName', 'Email', 'Nickname', 'PasswordHash', 'BirthDate', 'Role', 'Elo', 'IsDeleted'], users, (u) =>
    `(${u.id}, ${text(u.name)}, ${text(u.lastName)}, ${text(u.email)}, ${text(u.nickname)}, N'${hash(passwords[u.role])}', '${u.birth.replace(/-/g, '')}', N'${u.role}', ${elo.get(u.id) ?? 1200}, 0)`)}
${identity('Skills', ['Id', 'Code', 'Name', 'Description', 'Category', 'Difficulty', 'IsActive'], skills, (s) =>
    `(${s.id}, ${text(s.code)}, ${text(s.name)}, ${text(s.description)}, N'${s.category}', ${s.difficulty}, ${s.active ? 1 : 0})`)}
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [Level], [DeclarationDate]) VALUES
${rows(declarations, (d) => `(${d.player}, ${d.skill}, ${d.level}, DATEADD(day, ${d.day}, @Today))`)}
${identity('EloRules', ['Id', 'Name', 'KFactor'], [2, 3], (id) => `(${id}, ${text(rules[id].name)}, ${rules[id].k})`)}
${identity('Tournaments', ['Id', 'Name', 'Code', 'Description', 'StartDate', 'EndDate', 'Status', 'OrganizerId', 'Capacity', 'RequiredSkillIds', 'ChampionId', 'EloRuleId', 'SuspensionReason'], tournaments, (t) =>
    `(${t.id}, ${text(t.name)}, ${text(t.code)}, ${text(t.description)}, DATEADD(day, ${t.start}, @Today), DATEADD(day, ${t.end}, @Today), N'${t.status}', ${t.organizer}, ${t.capacity}, N'${JSON.stringify(t.required)}', ${t.champion ?? 'NULL'}, ${t.rule}, ${text(t.reason)})`)}
${identity('Registrations', ['Id', 'PlayerId', 'Status', 'TournamentId', 'RegisteredAt'], registrations, (r) =>
    `(${r.id}, ${r.player}, N'${r.status}', ${r.tournament.id}, ${at(r.at, 9)})`)}
${identity('Rounds', ['Id', 'Number', 'TournamentId'], rounds, (r) => `(${r.id}, ${r.number}, ${r.tournament})`)}
${identity('Battles', ['Id', 'Status', 'WinnerParticipantId', 'VerdictComment', 'FinishedAt', 'RoundId'], battles, (b) =>
    `(${b.id}, N'${b.status}', NULL, ${text(b.comment)}, ${b.status === 'Finished' ? at(b.finishedAt) : 'NULL'}, ${b.round})`)}
${identity('BattleParticipants', ['Id', 'RegistrationId', 'PlaysFirst', 'EloBefore', 'EloAfter', 'BattleId'], participants, (p) =>
    `(${p.id}, ${p.registration.id}, ${p.playsFirst ? 1 : 0}, ${p.before}, ${p.after ?? 'NULL'}, ${p.battle.id})`)}
${battles.filter((b) => b.winner).map((b) => `UPDATE [Battles] SET [WinnerParticipantId] = ${b.winner} WHERE [Id] = ${b.id};`).join('\n')}
INSERT INTO [BattleTurns] ([Number], [PlayerId], [SkillId], [BattleId], [CastAt]) VALUES
${rows(battles.flatMap((b) => b.turns.map((turn) => ({ ...turn, battle: b.id }))), (turn) =>
    `(${turn.number}, ${turn.player}, ${turn.skill}, ${turn.battle}, ${at(turn.at)})`)}
INSERT INTO [AuditLogs] ([OccurredAt], [EntityType], [EntityId], [Description], [ResponsibleUserId], [ResponsibleUser]) VALUES
${rows(audits, (a) => `(${at(a.days, a.hours)}, N'${a.type}', ${a.id}, ${text(a.description)}, ${a.user}, ${text(nick(a.user))})`)}
`;

  // Resumen para documentar el seed en Datos/README.md.
  function printSummary() {
    console.log('ELO final:', [...elo].sort((a, b) => b[1] - a[1]).map(([id, value]) => `${nick(id)} ${value}`).join(', '));
    for (const b of battles.filter((b) => b.status === 'Pending' || b.status === 'InArbitration')) {
      const [first, second] = participants.filter((p) => p.battle === b);
      const t = first.registration.tournament;
      const next = b.status === 'Pending' ? ` — turno ${b.turns.length + 1} de ${nick((b.turns.length % 2 === 0 ? first : second).registration.player)}` : '';
      console.log(`${t.code} (${t.status}) batalla ${b.id}: ${nick(first.registration.player)} contra ${nick(second.registration.player)}, ${b.status}${next}`);
    }
    console.log(`${users.length} usuarios, ${skills.length} skills, ${declarations.length} declaraciones, ${tournaments.length} torneos, ${registrations.length} inscripciones, ${rounds.length} rondas, ${battles.length} batallas, ${participants.length} participantes, ${battles.reduce((n, b) => n + b.turns.length, 0)} turnos, ${audits.length} auditorías.`);
  }
}
