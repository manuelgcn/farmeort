-- OD2-45, OD2-144. Base NUEVA; no ejecutar ambos scripts sobre la misma base.
-- sqlcmd -S .\SQLEXPRESS -E -C -b -f 65001 -v DatabaseName=FarmeORT -i <este archivo>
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
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [Skills] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(20) NOT NULL,
    [Name] nvarchar(40) NOT NULL,
    [Description] nvarchar(300) NOT NULL,
    [Category] nvarchar(20) NOT NULL,
    [Difficulty] int NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_Skills] PRIMARY KEY ([Id])
);

CREATE TABLE [Users] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(max) NOT NULL,
    [LastName] nvarchar(25) NOT NULL,
    [Email] nvarchar(254) NOT NULL,
    [Nickname] nvarchar(20) NOT NULL,
    [Password] nvarchar(25) NOT NULL,
    [BirthDate] datetime2 NOT NULL,
    [Role] nvarchar(20) NOT NULL,
    [Elo] int NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
);

CREATE TABLE [PlayerSkills] (
    [PlayerId] int NOT NULL,
    [SkillId] int NOT NULL,
    CONSTRAINT [PK_PlayerSkills] PRIMARY KEY ([PlayerId], [SkillId]),
    CONSTRAINT [FK_PlayerSkills_Skills_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Skills] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PlayerSkills_Users_PlayerId] FOREIGN KEY ([PlayerId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Sessions] (
    [Token] nvarchar(100) NOT NULL,
    [UserId] int NOT NULL,
    CONSTRAINT [PK_Sessions] PRIMARY KEY ([Token]),
    CONSTRAINT [FK_Sessions_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Tournaments] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(60) NOT NULL,
    [Code] nvarchar(20) NOT NULL,
    [Description] nvarchar(500) NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [OrganizerId] int NOT NULL,
    [Capacity] int NOT NULL,
    [RequiredSkillIds] nvarchar(max) NOT NULL,
    [ChampionId] int NULL,
    CONSTRAINT [PK_Tournaments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Tournaments_Users_ChampionId] FOREIGN KEY ([ChampionId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Tournaments_Users_OrganizerId] FOREIGN KEY ([OrganizerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Registrations] (
    [Id] int NOT NULL IDENTITY,
    [PlayerId] int NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [TournamentId] int NULL,
    CONSTRAINT [PK_Registrations] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Registrations_Tournaments_TournamentId] FOREIGN KEY ([TournamentId]) REFERENCES [Tournaments] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Registrations_Users_PlayerId] FOREIGN KEY ([PlayerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);

CREATE INDEX [IX_PlayerSkills_SkillId] ON [PlayerSkills] ([SkillId]);

CREATE INDEX [IX_Registrations_PlayerId] ON [Registrations] ([PlayerId]);

CREATE INDEX [IX_Registrations_TournamentId] ON [Registrations] ([TournamentId]);

CREATE INDEX [IX_Sessions_UserId] ON [Sessions] ([UserId]);

CREATE UNIQUE INDEX [IX_Skills_Code] ON [Skills] ([Code]);

CREATE INDEX [IX_Tournaments_ChampionId] ON [Tournaments] ([ChampionId]);

CREATE UNIQUE INDEX [IX_Tournaments_Code] ON [Tournaments] ([Code]);

CREATE INDEX [IX_Tournaments_OrganizerId] ON [Tournaments] ([OrganizerId]);

CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);

CREATE UNIQUE INDEX [IX_Users_Nickname] ON [Users] ([Nickname]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261003230145_Initial', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Users] ADD [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261004183957_SoftDeleteUsers', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
IF EXISTS (SELECT 1 FROM [PlayerSkills]) THROW 50000, 'PlayerSkills requires explicit recovery of Level and DeclarationDate before migration.', 1;

ALTER TABLE [PlayerSkills] ADD [Level] int NOT NULL;

ALTER TABLE [PlayerSkills] ADD [DeclarationDate] date NOT NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261004200000_PersistPlayerSkillDetails', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE TABLE [Rounds] (
    [Id] int NOT NULL IDENTITY,
    [Number] int NOT NULL,
    [TournamentId] int NOT NULL,
    CONSTRAINT [PK_Rounds] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Rounds_Tournaments_TournamentId] FOREIGN KEY ([TournamentId]) REFERENCES [Tournaments] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [BattleParticipants] (
    [Id] int NOT NULL IDENTITY,
    [RegistrationId] int NOT NULL,
    [PlaysFirst] bit NOT NULL,
    [EloBefore] int NOT NULL,
    [EloAfter] int NULL,
    [BattleId] int NOT NULL,
    CONSTRAINT [PK_BattleParticipants] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_BattleParticipants_Registrations_RegistrationId] FOREIGN KEY ([RegistrationId]) REFERENCES [Registrations] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Battles] (
    [Id] int NOT NULL IDENTITY,
    [Status] nvarchar(20) NOT NULL,
    [WinnerParticipantId] int NULL,
    [VerdictComment] nvarchar(500) NULL,
    [FinishedAt] datetime2 NULL,
    [RoundId] int NOT NULL,
    CONSTRAINT [PK_Battles] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Battles_BattleParticipants_WinnerParticipantId] FOREIGN KEY ([WinnerParticipantId]) REFERENCES [BattleParticipants] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Battles_Rounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [Rounds] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [BattleTurns] (
    [Id] int NOT NULL IDENTITY,
    [Number] int NOT NULL,
    [PlayerId] int NOT NULL,
    [SkillId] int NOT NULL,
    [BattleId] int NOT NULL,
    CONSTRAINT [PK_BattleTurns] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_BattleTurns_Battles_BattleId] FOREIGN KEY ([BattleId]) REFERENCES [Battles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_BattleTurns_Skills_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Skills] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_BattleTurns_Users_PlayerId] FOREIGN KEY ([PlayerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);

CREATE INDEX [IX_BattleParticipants_BattleId] ON [BattleParticipants] ([BattleId]);

CREATE INDEX [IX_BattleParticipants_RegistrationId] ON [BattleParticipants] ([RegistrationId]);

CREATE INDEX [IX_Battles_RoundId] ON [Battles] ([RoundId]);

CREATE INDEX [IX_Battles_WinnerParticipantId] ON [Battles] ([WinnerParticipantId]);

CREATE INDEX [IX_BattleTurns_BattleId] ON [BattleTurns] ([BattleId]);

CREATE INDEX [IX_BattleTurns_PlayerId] ON [BattleTurns] ([PlayerId]);

CREATE INDEX [IX_BattleTurns_SkillId] ON [BattleTurns] ([SkillId]);

CREATE INDEX [IX_Rounds_TournamentId] ON [Rounds] ([TournamentId]);

ALTER TABLE [BattleParticipants] ADD CONSTRAINT [FK_BattleParticipants_Battles_BattleId] FOREIGN KEY ([BattleId]) REFERENCES [Battles] ([Id]) ON DELETE CASCADE;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261007021532_PersistRoundsAndBattles', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [BattleTurns] ADD [CastAt] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00.0000000';

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261007131725_PersistBattleTurnCastAt', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
DECLARE @var nvarchar(max);
SELECT @var = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Users]') AND [c].[name] = N'Password');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [Users] DROP CONSTRAINT ' + @var + ';');
ALTER TABLE [Users] DROP COLUMN [Password];

ALTER TABLE [Users] ADD [PasswordHash] nvarchar(512) NOT NULL DEFAULT N'';

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261007165114_StorePasswordHash', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Registrations] ADD [RegisteredAt] date NOT NULL DEFAULT '0001-01-01';

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261007175518_PersistRegistrationRegisteredAt', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
DECLARE @var1 nvarchar(max);
SELECT @var1 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Registrations]') AND [c].[name] = N'RegisteredAt');
IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Registrations] DROP CONSTRAINT ' + @var1 + ';');
ALTER TABLE [Registrations] ALTER COLUMN [RegisteredAt] datetime2 NOT NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261008145427_StoreRegistrationTime', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE TABLE [EloRules] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(30) NOT NULL,
    [KFactor] int NOT NULL,
    CONSTRAINT [PK_EloRules] PRIMARY KEY ([Id])
);

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'KFactor', N'Name') AND [object_id] = OBJECT_ID(N'[EloRules]'))
    SET IDENTITY_INSERT [EloRules] ON;
INSERT INTO [EloRules] ([Id], [KFactor], [Name])
VALUES (1, 32, N'Estándar');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'KFactor', N'Name') AND [object_id] = OBJECT_ID(N'[EloRules]'))
    SET IDENTITY_INSERT [EloRules] OFF;

CREATE UNIQUE INDEX [IX_EloRules_Name] ON [EloRules] ([Name]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261021193433_AddEloRules', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Tournaments] ADD [ConcurrencyToken] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261102230322_AddTournamentConcurrencyToken', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE UNIQUE INDEX [IX_Registrations_TournamentId_PlayerId] ON [Registrations] ([TournamentId], [PlayerId]) WHERE [Status] = 'Accepted' AND [TournamentId] IS NOT NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261103005020_AddAcceptedRegistrationUniqueIndex', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Users] ADD [ConcurrencyToken] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261103021619_AddUserConcurrencyToken', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE TABLE [AuditLogs] (
    [Id] int NOT NULL IDENTITY,
    [OccurredAt] datetime2 NOT NULL,
    [EntityType] nvarchar(20) NOT NULL,
    [EntityId] int NOT NULL,
    [Description] nvarchar(max) NOT NULL,
    [ResponsibleUserId] int NOT NULL,
    [ResponsibleUser] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261105010633_AddAuditLogs', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Tournaments] ADD [EloRuleId] int NULL;

EXEC(N'UPDATE [Tournaments] SET [EloRuleId] = 1;');

DECLARE @var2 nvarchar(max);
SELECT @var2 = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Tournaments]') AND [c].[name] = N'EloRuleId');
IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [Tournaments] DROP CONSTRAINT ' + @var2 + ';');
ALTER TABLE [Tournaments] ALTER COLUMN [EloRuleId] int NOT NULL;

CREATE INDEX [IX_Tournaments_EloRuleId] ON [Tournaments] ([EloRuleId]);

ALTER TABLE [Tournaments] ADD CONSTRAINT [FK_Tournaments_EloRules_EloRuleId] FOREIGN KEY ([EloRuleId]) REFERENCES [EloRules] ([Id]) ON DELETE NO ACTION;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261106161116_AddTournamentEloRule', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Tournaments] ADD [SuspensionReason] nvarchar(200) NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261114153548_AddTournamentSuspensionReason', N'10.0.12');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE INDEX [IX_AuditLogs_EntityType_EntityId_OccurredAt] ON [AuditLogs] ([EntityType], [EntityId], [OccurredAt]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261114163220_AddAuditLogEntityRangeIndex', N'10.0.12');

COMMIT;
GO


-- Datos de demostración. Fechas relativas a la restauración; horas en UTC.
BEGIN TRANSACTION;
DECLARE @Now datetime2 = SYSUTCDATETIME();
DECLARE @Today date = CONVERT(date, @Now);
SET IDENTITY_INSERT [Users] ON;
INSERT INTO [Users] ([Id], [Name], [LastName], [Email], [Nickname], [PasswordHash], [BirthDate], [Role], [Elo], [IsDeleted]) VALUES
(1, N'Admin', N'FarmeORT', N'admin@farmeort.local', N'AdminFarmeORT', N'AQAAAAIAAYagAAAAELEBaYe9RXGbXMTpxk1UddGm2HJLgphl6nLeDSQ4dhjnHVhwlM7aSMu2V1apb9H12g==', '19900101', N'Administrator', 1200, 0),
(2, N'Organizador', N'FarmeORT', N'organizador@farmeort.local', N'OrganizaFarmeORT', N'AQAAAAIAAYagAAAAEF9901Z2OLfdLaJyQFbVcpG+z21tuCg6Ut6T3o+KFhxhD3/DwZMTIhJbWlwL+y8VQA==', '19900101', N'Organizer', 1200, 0),
(3, N'Organizadora', N'FarmeORT', N'organizador2@farmeort.local', N'OrganizaDos', N'AQAAAAIAAYagAAAAEJYGq0vlVG7zrR6Ys0ZEJVjA1VD+5hs4JJYwHyajqPcNYr5kEiVhaskv9HHpw2YTDQ==', '19900101', N'Organizer', 1200, 0),
(4, N'Jugador1', N'Prueba', N'jugador1@farmeort.local', N'Jugador1', N'AQAAAAIAAYagAAAAECui4GMkcaFZQtv+cH0mBNMPbeqlVtK83eYeNB6OBn11jpjwngYFW4pBf0EmpyZKQg==', '19900101', N'Player', 1216, 0),
(5, N'Jugador2', N'Prueba', N'jugador2@farmeort.local', N'Jugador2', N'AQAAAAIAAYagAAAAEILRHksmZWNj03/4iiLiuk6r/Ckfo3NGXG8tMz4UYwOfr8xGkhsgjVr74uGBTtHxMg==', '19900101', N'Player', 1184, 0),
(6, N'Jugador3', N'Prueba', N'jugador3@farmeort.local', N'Jugador3', N'AQAAAAIAAYagAAAAEJ5t2TCqXkoDdgqUinI7R8nI0PMANFIIiSjgrSGO4XrqBm5A7JiZJQsitttzt8g7qg==', '19900101', N'Player', 1216, 0),
(7, N'Jugador4', N'Prueba', N'jugador4@farmeort.local', N'Jugador4', N'AQAAAAIAAYagAAAAELl67GFX2j/qFNtuJnVFAAQ865q79VrK02KVVFi2vj/lSj0IDQqNTbreMTs6Fu9F+A==', '19900101', N'Player', 1184, 0),
(8, N'Jugador5', N'Prueba', N'jugador5@farmeort.local', N'Jugador5', N'AQAAAAIAAYagAAAAENeJwruyOjOa3xMZHiq5Budi4GG7SZR7aIZC1vKmWeLs177BMAR92ox7H7dZqut+sA==', '19900101', N'Player', 1200, 0),
(9, N'Jugador6', N'Prueba', N'jugador6@farmeort.local', N'Jugador6', N'AQAAAAIAAYagAAAAEJExW7GDNd/z8sAj51JNNyy8tYN6AabIt8adw+837CqhA+FmOdSBn9EofMk4mFvlPQ==', '19900101', N'Player', 1200, 0),
(10, N'Jugador7', N'Prueba', N'jugador7@farmeort.local', N'Jugador7', N'AQAAAAIAAYagAAAAEIU3JuDjHZib90XS0bou/uAf/Y3Lu3U1XStV6LKWO9i/DPJ6EJHJWQv1bNYH9/0XTA==', '19900101', N'Player', 1200, 0),
(11, N'Jugador8', N'Prueba', N'jugador8@farmeort.local', N'Jugador8', N'AQAAAAIAAYagAAAAEEc0JGeJKXjlVNOt8OjoV9eHUuJl7VkXKhAWmD2XmXXCJyWFlJdx3jWPzrpQ9cVK6g==', '19900101', N'Player', 1200, 0);
SET IDENTITY_INSERT [Users] OFF;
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

-- Ob2 (OD2-144). La regla 1, Estándar, la carga la migración AddEloRules.
SET IDENTITY_INSERT [EloRules] ON;
INSERT INTO [EloRules] ([Id], [Name], [KFactor]) VALUES (2, N'Competitivo', 40), (3, N'Exhibición', 0);
SET IDENTITY_INSERT [EloRules] OFF;
SET IDENTITY_INSERT [Tournaments] ON;
INSERT INTO [Tournaments] ([Id], [Name], [Code], [Description], [StartDate], [EndDate], [Status], [OrganizerId], [Capacity], [RequiredSkillIds], [ChampionId], [EloRuleId], [SuspensionReason]) VALUES
(3, N'Liga competitiva de prueba', N'COPA03', N'En curso con la regla Competitivo (K = 40) y AURA03 obligatoria.', DATEADD(day, -2, @Today), DATEADD(day, 5, @Today), N'InProgress', 2, 4, N'[3]', NULL, 2, NULL),
(4, N'Copa de turnos de prueba', N'COPA04', N'En curso con dos skills obligatorias y una batalla a medio jugar.', DATEADD(day, -1, @Today), DATEADD(day, 6, @Today), N'InProgress', 3, 4, N'[1,4]', NULL, 1, NULL),
(5, N'Copa suspendida de prueba', N'COPA05', N'Suspendida durante la primera ronda por un problema en la sede.', DATEADD(day, -3, @Today), DATEADD(day, 4, @Today), N'Suspended', 2, 4, N'[]', NULL, 1, N'Corte de luz en la sede; se retoma cuando vuelva la energía'),
(6, N'Exhibición finalizada de prueba', N'COPA06', N'Finalizada con la regla Exhibición (K = 0): no movió el ELO de nadie.', DATEADD(day, -30, @Today), DATEADD(day, -25, @Today), N'Finished', 3, 4, N'[]', 8, 3, NULL),
(7, N'Copa cancelada de prueba', N'COPA07', N'Cancelada por el Administrador durante la primera ronda.', DATEADD(day, -5, @Today), DATEADD(day, 2, @Today), N'Cancelled', 2, 4, N'[2]', NULL, 2, NULL);
SET IDENTITY_INSERT [Tournaments] OFF;
SET IDENTITY_INSERT [Registrations] ON;
INSERT INTO [Registrations] ([Id], [PlayerId], [Status], [TournamentId], [RegisteredAt]) VALUES
(17, 4, N'Accepted', 3, DATEADD(minute, -4320, @Now)),
(18, 5, N'Accepted', 3, DATEADD(minute, -4320, @Now)),
(19, 6, N'Accepted', 3, DATEADD(minute, -4320, @Now)),
(20, 7, N'Accepted', 3, DATEADD(minute, -4320, @Now)),
(21, 4, N'Accepted', 4, DATEADD(minute, -2880, @Now)),
(22, 5, N'Accepted', 4, DATEADD(minute, -2880, @Now)),
(23, 6, N'Accepted', 4, DATEADD(minute, -2880, @Now)),
(24, 7, N'Accepted', 4, DATEADD(minute, -2880, @Now)),
(25, 4, N'Accepted', 5, DATEADD(minute, -5760, @Now)),
(26, 5, N'Accepted', 5, DATEADD(minute, -5760, @Now)),
(27, 6, N'Accepted', 5, DATEADD(minute, -5760, @Now)),
(28, 7, N'Accepted', 5, DATEADD(minute, -5760, @Now)),
(29, 8, N'Accepted', 6, DATEADD(minute, -44640, @Now)),
(30, 9, N'Eliminated', 6, DATEADD(minute, -44640, @Now)),
(31, 10, N'Eliminated', 6, DATEADD(minute, -44640, @Now)),
(32, 11, N'Eliminated', 6, DATEADD(minute, -44640, @Now)),
(33, 8, N'Cancelled', 7, DATEADD(minute, -8640, @Now)),
(34, 9, N'Cancelled', 7, DATEADD(minute, -8640, @Now)),
(35, 10, N'Cancelled', 7, DATEADD(minute, -8640, @Now)),
(36, 11, N'Cancelled', 7, DATEADD(minute, -8640, @Now));
SET IDENTITY_INSERT [Registrations] OFF;
SET IDENTITY_INSERT [Rounds] ON;
INSERT INTO [Rounds] ([Id], [Number], [TournamentId]) VALUES (2, 1, 3), (3, 1, 4), (4, 1, 5), (5, 1, 6), (6, 2, 6), (7, 1, 7);
SET IDENTITY_INSERT [Rounds] OFF;
SET IDENTITY_INSERT [Battles] ON;
INSERT INTO [Battles] ([Id], [Status], [WinnerParticipantId], [VerdictComment], [FinishedAt], [RoundId]) VALUES
(5, N'Pending', NULL, NULL, NULL, 2),
(6, N'Pending', NULL, NULL, NULL, 2),
(7, N'Pending', NULL, NULL, NULL, 3),
(8, N'Pending', NULL, NULL, NULL, 3),
(9, N'Pending', NULL, NULL, NULL, 4),
(10, N'Pending', NULL, NULL, NULL, 4),
(11, N'Finished', NULL, N'Mejor control del aura en los cuatro turnos.', DATEADD(minute, -43020, @Now), 5),
(12, N'Finished', NULL, N'Remontada con el meme legendario en el último turno.', DATEADD(minute, -43020, @Now), 5),
(13, N'Finished', NULL, N'Final pareja, definida por la ejecución del paso orbital.', DATEADD(minute, -40140, @Now), 6),
(14, N'Cancelled', NULL, NULL, NULL, 7),
(15, N'Cancelled', NULL, NULL, NULL, 7);
SET IDENTITY_INSERT [Battles] OFF;
SET IDENTITY_INSERT [BattleParticipants] ON;
INSERT INTO [BattleParticipants] ([Id], [RegistrationId], [PlaysFirst], [EloBefore], [EloAfter], [BattleId]) VALUES
(9, 17, 1, 1216, NULL, 5),
(10, 18, 0, 1184, NULL, 5),
(11, 19, 1, 1216, NULL, 6),
(12, 20, 0, 1184, NULL, 6),
(13, 21, 1, 1216, NULL, 7),
(14, 23, 0, 1216, NULL, 7),
(15, 24, 1, 1184, NULL, 8),
(16, 22, 0, 1184, NULL, 8),
(17, 25, 1, 1216, NULL, 9),
(18, 28, 0, 1184, NULL, 9),
(19, 26, 1, 1184, NULL, 10),
(20, 27, 0, 1216, NULL, 10),
(21, 29, 1, 1200, 1200, 11),
(22, 30, 0, 1200, 1200, 11),
(23, 32, 1, 1200, 1200, 12),
(24, 31, 0, 1200, 1200, 12),
(25, 31, 1, 1200, 1200, 13),
(26, 29, 0, 1200, 1200, 13),
(27, 33, 1, 1200, NULL, 14),
(28, 34, 0, 1200, NULL, 14),
(29, 35, 1, 1200, NULL, 15),
(30, 36, 0, 1200, NULL, 15);
SET IDENTITY_INSERT [BattleParticipants] OFF;
UPDATE [Battles] SET [WinnerParticipantId] = 21 WHERE [Id] = 11;
UPDATE [Battles] SET [WinnerParticipantId] = 24 WHERE [Id] = 12;
UPDATE [Battles] SET [WinnerParticipantId] = 26 WHERE [Id] = 13;
INSERT INTO [BattleTurns] ([Number], [PlayerId], [SkillId], [BattleId], [CastAt]) VALUES
(1, 4, 3, 5, DATEADD(minute, -2810, @Now)),
(2, 5, 3, 5, DATEADD(minute, -2800, @Now)),
(1, 6, 1, 6, DATEADD(minute, -2810, @Now)),
(1, 7, 4, 8, DATEADD(minute, -1370, @Now)),
(2, 5, 1, 8, DATEADD(minute, -1360, @Now)),
(3, 7, 1, 8, DATEADD(minute, -1350, @Now)),
(1, 5, 2, 10, DATEADD(minute, -4250, @Now)),
(2, 6, 2, 10, DATEADD(minute, -4240, @Now)),
(1, 8, 1, 11, DATEADD(minute, -43130, @Now)),
(2, 9, 1, 11, DATEADD(minute, -43120, @Now)),
(3, 8, 2, 11, DATEADD(minute, -43110, @Now)),
(4, 9, 2, 11, DATEADD(minute, -43100, @Now)),
(5, 8, 3, 11, DATEADD(minute, -43090, @Now)),
(6, 9, 3, 11, DATEADD(minute, -43080, @Now)),
(7, 8, 4, 11, DATEADD(minute, -43070, @Now)),
(8, 9, 4, 11, DATEADD(minute, -43060, @Now)),
(1, 11, 1, 12, DATEADD(minute, -43130, @Now)),
(2, 10, 1, 12, DATEADD(minute, -43120, @Now)),
(3, 11, 2, 12, DATEADD(minute, -43110, @Now)),
(4, 10, 2, 12, DATEADD(minute, -43100, @Now)),
(5, 11, 3, 12, DATEADD(minute, -43090, @Now)),
(6, 10, 3, 12, DATEADD(minute, -43080, @Now)),
(7, 11, 4, 12, DATEADD(minute, -43070, @Now)),
(8, 10, 4, 12, DATEADD(minute, -43060, @Now)),
(1, 10, 1, 13, DATEADD(minute, -40250, @Now)),
(2, 8, 1, 13, DATEADD(minute, -40240, @Now)),
(3, 10, 2, 13, DATEADD(minute, -40230, @Now)),
(4, 8, 2, 13, DATEADD(minute, -40220, @Now)),
(5, 10, 3, 13, DATEADD(minute, -40210, @Now)),
(6, 8, 3, 13, DATEADD(minute, -40200, @Now)),
(7, 10, 4, 13, DATEADD(minute, -40190, @Now)),
(8, 8, 4, 13, DATEADD(minute, -40180, @Now)),
(1, 8, 2, 14, DATEADD(minute, -7130, @Now)),
(2, 9, 2, 14, DATEADD(minute, -7120, @Now));
INSERT INTO [AuditLogs] ([OccurredAt], [EntityType], [EntityId], [Description], [ResponsibleUserId], [ResponsibleUser]) VALUES
(DATEADD(minute, -86399, @Now), N'Skill', 1, N'Se creó la skill ''AURA01''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -86398, @Now), N'Skill', 2, N'Se creó la skill ''AURA02''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -86397, @Now), N'Skill', 3, N'Se creó la skill ''AURA03''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -86396, @Now), N'Skill', 4, N'Se creó la skill ''AURA04''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -86395, @Now), N'Skill', 5, N'Se creó la skill ''AURA05''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -86394, @Now), N'Skill', 6, N'Se creó la skill ''AURA06''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -72000, @Now), N'Skill', 4, N'Se modificó la skill: Dificultad: ''3'' → ''4''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -64800, @Now), N'Skill', 5, N'Se cambió el estado de la skill: Activa → Inactiva.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -64794, @Now), N'Skill', 6, N'Se cambió el estado de la skill: Activa → Inactiva.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -57600, @Now), N'Tournament', 6, N'Se creó el torneo ''COPA06''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -43140, @Now), N'Tournament', 6, N'Se cambió el estado del torneo: Abierto → En curso.', 3, N'OrganizaDos'),
(DATEADD(minute, -38880, @Now), N'Tournament', 6, N'Se cambió el estado del torneo: En curso → Finalizado.', 3, N'OrganizaDos'),
(DATEADD(minute, -17280, @Now), N'Tournament', 7, N'Se creó el torneo ''COPA07''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -16560, @Now), N'Tournament', 7, N'Se modificaron las skills obligatorias: ninguna → AURA02.', 2, N'OrganizaFarmeORT'),
(DATEADD(minute, -15840, @Now), N'Tournament', 7, N'Se modificó el torneo: Regla ELO: ''Estándar (#1)'' → ''Competitivo (#2)''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -14400, @Now), N'Tournament', 3, N'Se creó el torneo ''COPA03''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -13680, @Now), N'Tournament', 3, N'Se modificaron las skills obligatorias: ninguna → AURA03.', 2, N'OrganizaFarmeORT'),
(DATEADD(minute, -12960, @Now), N'Tournament', 4, N'Se creó el torneo ''COPA04''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -12240, @Now), N'Tournament', 4, N'Se modificaron las skills obligatorias: ninguna → AURA01, AURA04.', 3, N'OrganizaDos'),
(DATEADD(minute, -11520, @Now), N'Tournament', 5, N'Se creó el torneo ''COPA05''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -10080, @Now), N'Tournament', 2, N'Se creó el torneo ''COPA02''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -9360, @Now), N'Tournament', 2, N'Se modificaron las skills obligatorias: ninguna → AURA01, AURA02.', 3, N'OrganizaDos'),
(DATEADD(minute, -8640, @Now), N'Tournament', 1, N'Se creó el torneo ''COPA01''.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -7920, @Now), N'Tournament', 1, N'Se modificaron las skills obligatorias: ninguna → AURA01, AURA02.', 2, N'OrganizaFarmeORT'),
(DATEADD(minute, -7140, @Now), N'Tournament', 7, N'Se cambió el estado del torneo: Abierto → En curso.', 2, N'OrganizaFarmeORT'),
(DATEADD(minute, -5760, @Now), N'Tournament', 7, N'Se cambió el estado del torneo: En curso → Cancelado.', 1, N'AdminFarmeORT'),
(DATEADD(minute, -4260, @Now), N'Tournament', 5, N'Se cambió el estado del torneo: Abierto → En curso.', 2, N'OrganizaFarmeORT'),
(DATEADD(minute, -2820, @Now), N'Tournament', 3, N'Se cambió el estado del torneo: Abierto → En curso.', 2, N'OrganizaFarmeORT'),
(DATEADD(minute, -1440, @Now), N'Tournament', 5, N'Se cambió el estado del torneo: En curso → Suspendido. Motivo: Corte de luz en la sede; se retoma cuando vuelva la energía.', 2, N'OrganizaFarmeORT'),
(DATEADD(minute, -1380, @Now), N'Tournament', 2, N'Se cambió el estado del torneo: Abierto → En curso.', 3, N'OrganizaDos'),
(DATEADD(minute, -1380, @Now), N'Tournament', 4, N'Se cambió el estado del torneo: Abierto → En curso.', 3, N'OrganizaDos');

COMMIT;
GO
