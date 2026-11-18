-- OD2-45, OD2-144, OD2-147. Base NUEVA; no ejecutar ambos scripts sobre la misma base.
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


-- Datos de la demo (OD2-147). Fechas relativas a la restauración; horas en UTC.
BEGIN TRANSACTION;
DECLARE @Now datetime2 = SYSUTCDATETIME();
DECLARE @Today date = CONVERT(date, @Now);
SET IDENTITY_INSERT [Users] ON;
INSERT INTO [Users] ([Id], [Name], [LastName], [Email], [Nickname], [PasswordHash], [BirthDate], [Role], [Elo], [IsDeleted]) VALUES
(1, N'Lucía', N'Herrera', N'admin@farmeort.local', N'LuciaHerrera', N'AQAAAAIAAYagAAAAECsKRmK8YyMuddYDkzzCRGg1mjBicAkbqiPv/+di8V9mNyfQdnsc++duVZRli5R3eA==', '19880412', N'Administrator', 1200, 0),
(2, N'Martín', N'Pereira', N'organizador@farmeort.local', N'MartinPereira', N'AQAAAAIAAYagAAAAEFLa8ODG6d8b2dUmNuHntgJyN0WLPdtPlF+xKSlLaBPuCF2Yg5CeeoNuNj0Q1mYkQQ==', '19900903', N'Organizer', 1200, 0),
(3, N'Sofía', N'Méndez', N'sofia@farmeort.local', N'SofiMendez', N'AQAAAAIAAYagAAAAEG0T/2B5kNE4zWFAvqOFeoSdlx7bBKijlb1hi+nEA22zxQ4yyKGFUJ3dgqFdah+EhQ==', '19930127', N'Organizer', 1200, 0),
(4, N'Valentina', N'Suárez', N'valentina@farmeort.local', N'ValeAura', N'AQAAAAIAAYagAAAAEEpg5ttlHAFWlH60lmtIQLa33k/tIJG1G5cMPvv6FxnxPE7fE07OXAtSu4ra78hTtw==', '20010314', N'Player', 1184, 0),
(5, N'Joaquín', N'Rodríguez', N'joaquin@farmeort.local', N'JoacoFlow', N'AQAAAAIAAYagAAAAECXt5QjrVkxIMaTLSXZ9OTcDf5ZoCsi9HRa9dFftdPJXve4KwyF/31W9R10IOeHglw==', '19990722', N'Player', 1171, 0),
(6, N'Camila', N'Silva', N'camila@farmeort.local', N'CamiStare', N'AQAAAAIAAYagAAAAECMXOh1Y6vHB61md9F7mHW8yy0NfeJCYqTWVRrZD6Ow6qXhcAw3RrGjsgTIVi4s4cg==', '20031105', N'Player', 1261, 0),
(7, N'Santiago', N'Pérez', N'santiago@farmeort.local', N'SantiSixSeven', N'AQAAAAIAAYagAAAAEO+zJV7lrkrOKzGOwIb1k4FqvYpTtMCsJ7CiRvl5/JHyyEZWB8zyneYb5+/mj8AxOA==', '20000130', N'Player', 1179, 0),
(8, N'Florencia', N'Gómez', N'florencia@farmeort.local', N'FlorTralalero', N'AQAAAAIAAYagAAAAEK59nGu52mGbYSaM3xvM5oeiYlzIEohJresOUwGaNu7pfYkyI7cCxJhg6UaeRbgV2g==', '20020518', N'Player', 1205, 0),
(9, N'Mateo', N'Martínez', N'mateo@farmeort.local', N'MateoBeat', N'AQAAAAIAAYagAAAAECAyy3sd4wNWxYlq7mD0Z7j6lekyvaA/TeAUwCeyC6JiPrKmqCkX2NbGgxDsM0rhNA==', '20040909', N'Player', 1166, 0),
(10, N'Agustina', N'López', N'agustina@farmeort.local', N'AguMoonwalk', N'AQAAAAIAAYagAAAAEGyw2sEMsmSRr5nyxiH4s6x6fImkuEoi5aGOG5lyXLJWiviPwc8K1lxUtgLY5UWJaA==', '19981202', N'Player', 1234, 0),
(11, N'Nicolás', N'Fernández', N'nicolas@farmeort.local', N'NicoGriddy', N'AQAAAAIAAYagAAAAEEI5Z9mEBcZ/MbCVhPSy7Lh7wYNDULGcJukv9FpZOyytW8S3I+tAd+WBHZQaNQ8Gtw==', '20050427', N'Player', 1200, 0),
(12, N'Martina', N'Díaz', N'martina@farmeort.local', N'MartuVibes', N'AQAAAAIAAYagAAAAEC4x/J0vt7lRyva/PJ0zvo0PQqAwUVx95BnilCl3kMwxp5DSJWhCbsnwVXDeflspLg==', '20060815', N'Player', 1200, 0),
(13, N'Facundo', N'Sosa', N'facundo@farmeort.local', N'FacuBeatbox', N'AQAAAAIAAYagAAAAEICwTQ1r5Myj4joF6jhuZ+XAFQOK7lbqiP9sRy9dw5yIrR55EreHGFYwVwtSwmHPgg==', '19970211', N'Player', 1200, 0),
(14, N'Julieta', N'Castro', N'julieta@farmeort.local', N'JuliChill', N'AQAAAAIAAYagAAAAEKuYgJHDqtH6r+pHXgcbmifjX9nJW/OQNIa70Jb+bh3Wb/XHlvh2TaujCP/9dA6irg==', '20030603', N'Player', 1184, 0),
(15, N'Diego', N'Núñez', N'diego@farmeort.local', N'DiegoRayo', N'AQAAAAIAAYagAAAAECViuHkchcGkYh8g+qrmZVpz8mNst3hs1Zt3kP4O1kPzQLzD8P/NsmRT48YqQvXUXg==', '20011019', N'Player', 1216, 0),
(16, N'Lucas', N'Ramírez', N'lucas@farmeort.local', N'LucasCroco', N'AQAAAAIAAYagAAAAELb+JHywowuf+gMxoaU6uBhDr26610mEYOR5cLzITGZgoTUF7jGhKH6qhhJeWYmviQ==', '20070308', N'Player', 1200, 0),
(17, N'Paula', N'Acosta', N'paula@farmeort.local', N'PauGroove', N'AQAAAAIAAYagAAAAEIxnCUS+Vv2PP4RMRAhlzlyNdRQeOUXgkpi/Cgo3EM9P43CshXiHKphi+2p4r4BhRA==', '20001224', N'Player', 1200, 0),
(18, N'Bruno', N'Cabrera', N'bruno@farmeort.local', N'BrunoCabrera', N'AQAAAAIAAYagAAAAEIeFtLqHmOcd1mriZ3E2G0zVnV+3PhUfYmlyXDZMbZUpCY8fAWJQMeFrxrHshckROQ==', '20020202', N'Player', 1200, 0);
SET IDENTITY_INSERT [Users] OFF;

SET IDENTITY_INSERT [Skills] ON;
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES
(1, N'SIXSEVEN', N'Six-Seven', N'Las dos manos suben y bajan alternadas, como una balanza, mientras se dice «six-seven» con total seriedad.', N'Gestual', 2, 1),
(2, N'AURASTARE', N'Aura Farming Stare', N'Mirada fija y serena al horizonte, sin pestañear, mientras el viento (real o imaginario) mueve el pelo.', N'Gestual', 3, 1),
(3, N'TRALALERO', N'Tralalero Tralala', N'Canto rítmico del meme del tiburón con zapatillas, respetando el tono y las pausas del audio original.', N'Vocal', 2, 1),
(4, N'MOONWALK', N'Moonwalk', N'Deslizamiento hacia atrás que simula caminar hacia adelante. El paso clásico que nunca pasa de moda.', N'Baile', 4, 1),
(5, N'HARLEMSHAKE', N'Harlem Shake', N'Baile grupal de 2013. Se retiró del catálogo porque ya no se usa en torneos; los repertorios que lo tenían lo conservan.', N'Baile', 3, 0),
(6, N'DABBING', N'Dab', N'Esconder la cara en el codo con el otro brazo extendido. Se retiró por ser tan común que dejó de sumar aura.', N'Gestual', 1, 0),
(7, N'GRIDDY', N'Griddy', N'Pasos cortos de talón con los brazos balanceándose y las manos formando anteojos. Ideal para festejar.', N'Baile', 3, 1),
(8, N'BEATBOX', N'Beatbox de batalla', N'Base rítmica hecha solo con la boca: bombo, caja y platillos, sin perder el tempo durante todo el turno.', N'Vocal', 5, 1),
(9, N'RICKROLL', N'Rickroll', N'Cantar el estribillo de «Never Gonna Give You Up» justo cuando el rival menos lo espera.', N'Meme', 2, 1),
(10, N'CHILLGUY', N'Chill Guy', N'Manos en los bolsillos, sonrisa tranquila y cero apuro. Transmitir calma absoluta frente a la presión.', N'Meme', 1, 1),
(11, N'BOMBARDIRO', N'Bombardiro Crocodilo', N'Narración dramática del cocodrilo bombardero, con efectos de sonido y gestos de vuelo incluidos.', N'Meme', 3, 1),
(12, N'TUNGSAHUR', N'Tung Tung Sahur', N'Golpes rítmicos de «tung tung tung» que suben de intensidad hasta el grito final de «sahur».', N'Vocal', 3, 1),
(13, N'MEWING', N'Mewing', N'Mandíbula marcada y lengua contra el paladar, de perfil a la cámara. Poco movimiento, mucha presencia.', N'Gestual', 1, 1);
SET IDENTITY_INSERT [Skills] OFF;

INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [Level], [DeclarationDate]) VALUES
(4, 1, 5, DATEADD(day, -85, @Today)),
(4, 2, 4, DATEADD(day, -85, @Today)),
(4, 3, 4, DATEADD(day, -85, @Today)),
(4, 4, 3, DATEADD(day, -85, @Today)),
(4, 7, 5, DATEADD(day, -85, @Today)),
(4, 9, 3, DATEADD(day, -85, @Today)),
(4, 10, 2, DATEADD(day, -85, @Today)),
(4, 13, 4, DATEADD(day, -85, @Today)),
(5, 1, 4, DATEADD(day, -84, @Today)),
(5, 2, 3, DATEADD(day, -84, @Today)),
(5, 3, 5, DATEADD(day, -84, @Today)),
(5, 4, 2, DATEADD(day, -84, @Today)),
(5, 5, 3, DATEADD(day, -84, @Today)),
(5, 8, 4, DATEADD(day, -84, @Today)),
(5, 12, 3, DATEADD(day, -84, @Today)),
(6, 1, 3, DATEADD(day, -83, @Today)),
(6, 2, 5, DATEADD(day, -83, @Today)),
(6, 4, 4, DATEADD(day, -83, @Today)),
(6, 7, 3, DATEADD(day, -83, @Today)),
(6, 10, 4, DATEADD(day, -83, @Today)),
(6, 13, 5, DATEADD(day, -83, @Today)),
(7, 1, 5, DATEADD(day, -82, @Today)),
(7, 2, 3, DATEADD(day, -82, @Today)),
(7, 3, 2, DATEADD(day, -82, @Today)),
(7, 4, 3, DATEADD(day, -82, @Today)),
(7, 7, 4, DATEADD(day, -82, @Today)),
(7, 11, 3, DATEADD(day, -82, @Today)),
(8, 1, 3, DATEADD(day, -85, @Today)),
(8, 2, 4, DATEADD(day, -85, @Today)),
(8, 3, 5, DATEADD(day, -85, @Today)),
(8, 4, 3, DATEADD(day, -85, @Today)),
(8, 5, 2, DATEADD(day, -85, @Today)),
(8, 9, 4, DATEADD(day, -85, @Today)),
(8, 11, 5, DATEADD(day, -85, @Today)),
(9, 1, 4, DATEADD(day, -84, @Today)),
(9, 2, 2, DATEADD(day, -84, @Today)),
(9, 3, 3, DATEADD(day, -84, @Today)),
(9, 4, 5, DATEADD(day, -84, @Today)),
(9, 8, 5, DATEADD(day, -84, @Today)),
(9, 12, 4, DATEADD(day, -84, @Today)),
(10, 1, 2, DATEADD(day, -83, @Today)),
(10, 2, 4, DATEADD(day, -83, @Today)),
(10, 3, 3, DATEADD(day, -83, @Today)),
(10, 4, 5, DATEADD(day, -83, @Today)),
(10, 7, 4, DATEADD(day, -83, @Today)),
(10, 10, 3, DATEADD(day, -83, @Today)),
(10, 13, 2, DATEADD(day, -83, @Today)),
(11, 1, 4, DATEADD(day, -82, @Today)),
(11, 2, 3, DATEADD(day, -82, @Today)),
(11, 3, 2, DATEADD(day, -82, @Today)),
(11, 4, 4, DATEADD(day, -82, @Today)),
(11, 7, 5, DATEADD(day, -82, @Today)),
(11, 11, 2, DATEADD(day, -82, @Today)),
(12, 1, 3, DATEADD(day, -85, @Today)),
(12, 2, 5, DATEADD(day, -85, @Today)),
(12, 3, 4, DATEADD(day, -85, @Today)),
(12, 9, 5, DATEADD(day, -85, @Today)),
(12, 10, 2, DATEADD(day, -85, @Today)),
(12, 13, 3, DATEADD(day, -85, @Today)),
(13, 1, 2, DATEADD(day, -84, @Today)),
(13, 2, 2, DATEADD(day, -84, @Today)),
(13, 3, 3, DATEADD(day, -84, @Today)),
(13, 4, 3, DATEADD(day, -84, @Today)),
(13, 8, 5, DATEADD(day, -84, @Today)),
(13, 12, 5, DATEADD(day, -84, @Today)),
(14, 1, 4, DATEADD(day, -83, @Today)),
(14, 2, 4, DATEADD(day, -83, @Today)),
(14, 3, 3, DATEADD(day, -83, @Today)),
(14, 9, 2, DATEADD(day, -83, @Today)),
(14, 10, 5, DATEADD(day, -83, @Today)),
(14, 13, 4, DATEADD(day, -83, @Today)),
(15, 1, 5, DATEADD(day, -82, @Today)),
(15, 2, 4, DATEADD(day, -82, @Today)),
(15, 4, 2, DATEADD(day, -82, @Today)),
(15, 7, 3, DATEADD(day, -82, @Today)),
(15, 8, 3, DATEADD(day, -82, @Today)),
(15, 11, 4, DATEADD(day, -82, @Today)),
(16, 1, 3, DATEADD(day, -85, @Today)),
(16, 2, 3, DATEADD(day, -85, @Today)),
(16, 3, 4, DATEADD(day, -85, @Today)),
(16, 4, 3, DATEADD(day, -85, @Today)),
(16, 11, 5, DATEADD(day, -85, @Today)),
(16, 12, 2, DATEADD(day, -85, @Today)),
(17, 1, 4, DATEADD(day, -84, @Today)),
(17, 2, 5, DATEADD(day, -84, @Today)),
(17, 3, 2, DATEADD(day, -84, @Today)),
(17, 4, 4, DATEADD(day, -84, @Today)),
(17, 7, 4, DATEADD(day, -84, @Today)),
(17, 9, 3, DATEADD(day, -84, @Today)),
(18, 1, 2, DATEADD(day, -83, @Today)),
(18, 3, 3, DATEADD(day, -83, @Today)),
(18, 10, 2, DATEADD(day, -83, @Today));
SET IDENTITY_INSERT [EloRules] ON;
INSERT INTO [EloRules] ([Id], [Name], [KFactor]) VALUES
(2, N'Competitivo', 40),
(3, N'Exhibición', 0);
SET IDENTITY_INSERT [EloRules] OFF;

SET IDENTITY_INSERT [Tournaments] ON;
INSERT INTO [Tournaments] ([Id], [Name], [Code], [Description], [StartDate], [EndDate], [Status], [OrganizerId], [Capacity], [RequiredSkillIds], [ChampionId], [EloRuleId], [SuspensionReason]) VALUES
(1, N'Gran Final de Aura 2026', N'GRANFINAL26', N'El torneo más convocante de la temporada: ocho jugadores, tres rondas y una final que se definió en el último turno.', DATEADD(day, -40, @Today), DATEADD(day, -38, @Today), N'Finished', 3, 8, N'[2]', 6, 1, NULL),
(2, N'Exhibición Solidaria', N'SOLIDARIA26', N'Exhibición a beneficio con la regla Exhibición (K = 0): se juega por la causa y los resultados no mueven el ELO.', DATEADD(day, -25, @Today), DATEADD(day, -24, @Today), N'Finished', 2, 4, N'[]', 14, 3, NULL),
(3, N'Copa Costa Azul', N'COSTAAZUL', N'Edición en la costa con la regla Competitivo. Se canceló en la primera ronda porque la sede no pudo garantizar el evento.', DATEADD(day, -12, @Today), DATEADD(day, -10, @Today), N'Cancelled', 2, 4, N'[3]', NULL, 2, NULL),
(4, N'Copa del Sur', N'COPADELSUR', N'Torneo regional de cuatro jugadores. Quedó en pausa por un problema en la sede y se reanuda en cuanto se resuelva.', DATEADD(day, -6, @Today), DATEADD(day, 2, @Today), N'Suspended', 2, 4, N'[]', NULL, 1, N'Corte de luz en la sede; se retoma cuando vuelva la energía'),
(5, N'Desafío de Campeones', N'DESAFIO26', N'Cuatro jugadores con experiencia y la regla Competitivo (K = 40): cada victoria pesa más en el ranking.', DATEADD(day, -4, @Today), DATEADD(day, 3, @Today), N'InProgress', 2, 4, N'[4]', NULL, 2, NULL),
(6, N'Liga de los Jueves', N'LIGAJUEVES', N'Liga semanal del club. Dos skills obligatorias para que todos muestren lo básico del aura.', DATEADD(day, -3, @Today), DATEADD(day, 4, @Today), N'InProgress', 2, 4, N'[1,2]', NULL, 1, NULL),
(7, N'Torneo Aniversario FarmeORT', N'ANIVERSARIO', N'Celebramos un año de FarmeORT con ocho jugadores y Six-Seven como skill obligatoria en todas las batallas.', DATEADD(day, -1, @Today), DATEADD(day, 6, @Today), N'InProgress', 2, 8, N'[1]', NULL, 1, NULL),
(8, N'Copa Nuevos Talentos', N'TALENTOS26', N'Pensada para quienes recién empiezan: cupo de ocho jugadores y las dos skills básicas como obligatorias.', DATEADD(day, 5, @Today), DATEADD(day, 8, @Today), N'Open', 2, 8, N'[1,2]', NULL, 1, NULL),
(9, N'Liga Nocturna', N'NOCTURNA26', N'Batallas después de hora para quienes farmean aura de noche. Cupo de ocho e inscripciones abiertas.', DATEADD(day, 7, @Today), DATEADD(day, 10, @Today), N'Open', 2, 8, N'[]', NULL, 1, NULL),
(10, N'Copa Relámpago', N'RELAMPAGO', N'Formato corto de cuatro jugadores que se juega en una sola tarde. El cupo ya está completo.', DATEADD(day, 3, @Today), DATEADD(day, 4, @Today), N'Open', 3, 4, N'[]', NULL, 2, NULL);
SET IDENTITY_INSERT [Tournaments] OFF;

SET IDENTITY_INSERT [Registrations] ON;
INSERT INTO [Registrations] ([Id], [PlayerId], [Status], [TournamentId], [RegisteredAt]) VALUES
(1, 4, N'Eliminated', 1, DATEADD(minute, -84420, @Now)),
(2, 5, N'Eliminated', 1, DATEADD(minute, -81180, @Now)),
(3, 6, N'Accepted', 1, DATEADD(minute, -77940, @Now)),
(4, 7, N'Eliminated', 1, DATEADD(minute, -74700, @Now)),
(5, 8, N'Eliminated', 1, DATEADD(minute, -71460, @Now)),
(6, 9, N'Eliminated', 1, DATEADD(minute, -68220, @Now)),
(7, 10, N'Eliminated', 1, DATEADD(minute, -64980, @Now)),
(8, 11, N'Eliminated', 1, DATEADD(minute, -61740, @Now)),
(9, 12, N'Eliminated', 2, DATEADD(minute, -48420, @Now)),
(10, 13, N'Eliminated', 2, DATEADD(minute, -45540, @Now)),
(11, 14, N'Accepted', 2, DATEADD(minute, -42660, @Now)),
(12, 16, N'Eliminated', 2, DATEADD(minute, -39780, @Now)),
(13, 12, N'Cancelled', 3, DATEADD(minute, -26820, @Now)),
(14, 13, N'Cancelled', 3, DATEADD(minute, -24660, @Now)),
(15, 16, N'Cancelled', 3, DATEADD(minute, -22500, @Now)),
(16, 17, N'Cancelled', 3, DATEADD(minute, -20340, @Now)),
(17, 4, N'Accepted', 4, DATEADD(minute, -18180, @Now)),
(18, 9, N'Accepted', 4, DATEADD(minute, -16020, @Now)),
(19, 13, N'Accepted', 4, DATEADD(minute, -13860, @Now)),
(20, 16, N'Accepted', 4, DATEADD(minute, -11700, @Now)),
(21, 7, N'Eliminated', 5, DATEADD(minute, -15300, @Now)),
(22, 8, N'Accepted', 5, DATEADD(minute, -13140, @Now)),
(23, 9, N'Eliminated', 5, DATEADD(minute, -10980, @Now)),
(24, 10, N'Accepted', 5, DATEADD(minute, -8820, @Now)),
(25, 4, N'Accepted', 6, DATEADD(minute, -12420, @Now)),
(26, 12, N'Accepted', 6, DATEADD(minute, -10620, @Now)),
(27, 14, N'Accepted', 6, DATEADD(minute, -8820, @Now)),
(28, 16, N'Accepted', 6, DATEADD(minute, -7020, @Now)),
(29, 4, N'Accepted', 7, DATEADD(minute, -10980, @Now)),
(30, 5, N'Eliminated', 7, DATEADD(minute, -9900, @Now)),
(31, 6, N'Accepted', 7, DATEADD(minute, -8820, @Now)),
(32, 11, N'Accepted', 7, DATEADD(minute, -7740, @Now)),
(33, 15, N'Accepted', 7, DATEADD(minute, -6660, @Now)),
(34, 17, N'Accepted', 7, DATEADD(minute, -5580, @Now)),
(35, 12, N'Accepted', 7, DATEADD(minute, -4500, @Now)),
(36, 14, N'Eliminated', 7, DATEADD(minute, -3420, @Now)),
(37, 5, N'Accepted', 8, DATEADD(minute, -6660, @Now)),
(38, 6, N'Accepted', 8, DATEADD(minute, -5837, @Now)),
(39, 7, N'Accepted', 8, DATEADD(minute, -5014, @Now)),
(40, 9, N'Accepted', 8, DATEADD(minute, -4191, @Now)),
(41, 10, N'Accepted', 8, DATEADD(minute, -3369, @Now)),
(42, 15, N'Accepted', 8, DATEADD(minute, -2546, @Now)),
(43, 17, N'Accepted', 8, DATEADD(minute, -1723, @Now)),
(44, 4, N'Accepted', 9, DATEADD(minute, -5220, @Now)),
(45, 12, N'Accepted', 9, DATEADD(minute, -4356, @Now)),
(46, 13, N'Accepted', 9, DATEADD(minute, -3492, @Now)),
(47, 14, N'Accepted', 9, DATEADD(minute, -2628, @Now)),
(48, 16, N'Accepted', 9, DATEADD(minute, -1764, @Now)),
(49, 8, N'Accepted', 10, DATEADD(minute, -3780, @Now)),
(50, 11, N'Accepted', 10, DATEADD(minute, -3060, @Now)),
(51, 15, N'Accepted', 10, DATEADD(minute, -2340, @Now)),
(52, 17, N'Accepted', 10, DATEADD(minute, -1620, @Now));
SET IDENTITY_INSERT [Registrations] OFF;

SET IDENTITY_INSERT [Rounds] ON;
INSERT INTO [Rounds] ([Id], [Number], [TournamentId]) VALUES
(1, 1, 1),
(2, 2, 1),
(3, 3, 1),
(4, 1, 2),
(5, 2, 2),
(6, 1, 3),
(7, 1, 4),
(8, 1, 5),
(9, 1, 6),
(10, 2, 5),
(11, 1, 7);
SET IDENTITY_INSERT [Rounds] OFF;

SET IDENTITY_INSERT [Battles] ON;
INSERT INTO [Battles] ([Id], [Status], [WinnerParticipantId], [VerdictComment], [FinishedAt], [RoundId]) VALUES
(1, N'Finished', NULL, N'Remontada en los dos últimos turnos; el jurado destacó la presencia escénica del cierre.', DATEADD(minute, -57420, @Now), 1),
(2, N'Finished', NULL, N'Batalla muy pareja. La definió la precisión de la ejecución, sin un solo tropiezo.', DATEADD(minute, -57405, @Now), 1),
(3, N'Finished', NULL, N'Superioridad clara desde el primer turno: el rival nunca encontró el ritmo.', DATEADD(minute, -57390, @Now), 1),
(4, N'Finished', NULL, N'El público pidió revancha, pero la seguridad en la skill obligatoria inclinó la balanza.', DATEADD(minute, -57375, @Now), 1),
(5, N'Finished', NULL, N'Creatividad por encima de la dificultad: combinó memes y gestos con mucha naturalidad.', DATEADD(minute, -55980, @Now), 2),
(6, N'Finished', NULL, N'Final de alto nivel. Se impuso por la calma con la que cerró cada uno de sus turnos.', DATEADD(minute, -55965, @Now), 2),
(7, N'Finished', NULL, N'Ganó por control total del aura: las cuatro skills salieron limpias y la obligatoria llegó en el momento justo.', DATEADD(minute, -54540, @Now), 3),
(8, N'Finished', NULL, N'Remontada en los dos últimos turnos; el jurado destacó la presencia escénica del cierre.', DATEADD(minute, -35820, @Now), 4),
(9, N'Finished', NULL, N'Batalla muy pareja. La definió la precisión de la ejecución, sin un solo tropiezo.', DATEADD(minute, -35805, @Now), 4),
(10, N'Finished', NULL, N'Superioridad clara desde el primer turno: el rival nunca encontró el ritmo.', DATEADD(minute, -34380, @Now), 5),
(11, N'Cancelled', NULL, NULL, NULL, 6),
(12, N'Cancelled', NULL, NULL, NULL, 6),
(13, N'Pending', NULL, NULL, NULL, 7),
(14, N'Pending', NULL, NULL, NULL, 7),
(15, N'Finished', NULL, N'Remontada en los dos últimos turnos; el jurado destacó la presencia escénica del cierre.', DATEADD(minute, -5580, @Now), 8),
(16, N'Finished', NULL, N'Batalla muy pareja. La definió la precisión de la ejecución, sin un solo tropiezo.', DATEADD(minute, -5565, @Now), 8),
(17, N'Pending', NULL, NULL, NULL, 9),
(18, N'Pending', NULL, NULL, NULL, 9),
(19, N'InArbitration', NULL, NULL, NULL, 10),
(20, N'Finished', NULL, N'Final de alto nivel. Se impuso por la calma con la que cerró cada uno de sus turnos.', DATEADD(minute, -1260, @Now), 11),
(21, N'Pending', NULL, NULL, NULL, 11),
(22, N'InArbitration', NULL, NULL, NULL, 11),
(23, N'Finished', NULL, N'Batalla muy pareja. La definió la precisión de la ejecución, sin un solo tropiezo.', DATEADD(minute, -1215, @Now), 11);
SET IDENTITY_INSERT [Battles] OFF;

SET IDENTITY_INSERT [BattleParticipants] ON;
INSERT INTO [BattleParticipants] ([Id], [RegistrationId], [PlaysFirst], [EloBefore], [EloAfter], [BattleId]) VALUES
(1, 1, 1, 1200, 1184, 1),
(2, 8, 0, 1200, 1216, 1),
(3, 2, 1, 1200, 1184, 2),
(4, 7, 0, 1200, 1216, 2),
(5, 3, 1, 1200, 1216, 3),
(6, 6, 0, 1200, 1184, 3),
(7, 4, 1, 1200, 1216, 4),
(8, 5, 0, 1200, 1184, 4),
(9, 3, 1, 1216, 1232, 5),
(10, 8, 0, 1216, 1200, 5),
(11, 4, 1, 1216, 1200, 6),
(12, 7, 0, 1216, 1232, 6),
(13, 3, 1, 1232, 1248, 7),
(14, 7, 0, 1232, 1216, 7),
(15, 9, 1, 1200, 1200, 8),
(16, 12, 0, 1200, 1200, 8),
(17, 10, 1, 1200, 1200, 9),
(18, 11, 0, 1200, 1200, 9),
(19, 9, 1, 1200, 1200, 10),
(20, 11, 0, 1200, 1200, 10),
(21, 13, 1, 1200, NULL, 11),
(22, 16, 0, 1200, NULL, 11),
(23, 14, 1, 1200, NULL, 12),
(24, 15, 0, 1200, NULL, 12),
(25, 19, 1, 1200, NULL, 13),
(26, 18, 0, 1184, NULL, 13),
(27, 20, 1, 1200, NULL, 14),
(28, 17, 0, 1184, NULL, 14),
(29, 24, 1, 1216, 1234, 15),
(30, 23, 0, 1184, 1166, 15),
(31, 21, 1, 1200, 1179, 16),
(32, 22, 0, 1184, 1205, 16),
(33, 26, 1, 1200, NULL, 17),
(34, 25, 0, 1184, NULL, 17),
(35, 27, 1, 1200, NULL, 18),
(36, 28, 0, 1200, NULL, 18),
(37, 24, 1, 1234, NULL, 19),
(38, 22, 0, 1205, NULL, 19),
(39, 31, 1, 1248, 1261, 20),
(40, 30, 0, 1184, 1171, 20),
(41, 32, 1, 1200, NULL, 21),
(42, 29, 0, 1184, NULL, 21),
(43, 35, 1, 1200, NULL, 22),
(44, 34, 0, 1200, NULL, 22),
(45, 36, 1, 1200, 1184, 23),
(46, 33, 0, 1200, 1216, 23);
SET IDENTITY_INSERT [BattleParticipants] OFF;

UPDATE [Battles] SET [WinnerParticipantId] = 2 WHERE [Id] = 1;
UPDATE [Battles] SET [WinnerParticipantId] = 4 WHERE [Id] = 2;
UPDATE [Battles] SET [WinnerParticipantId] = 5 WHERE [Id] = 3;
UPDATE [Battles] SET [WinnerParticipantId] = 7 WHERE [Id] = 4;
UPDATE [Battles] SET [WinnerParticipantId] = 9 WHERE [Id] = 5;
UPDATE [Battles] SET [WinnerParticipantId] = 12 WHERE [Id] = 6;
UPDATE [Battles] SET [WinnerParticipantId] = 13 WHERE [Id] = 7;
UPDATE [Battles] SET [WinnerParticipantId] = 15 WHERE [Id] = 8;
UPDATE [Battles] SET [WinnerParticipantId] = 18 WHERE [Id] = 9;
UPDATE [Battles] SET [WinnerParticipantId] = 20 WHERE [Id] = 10;
UPDATE [Battles] SET [WinnerParticipantId] = 29 WHERE [Id] = 15;
UPDATE [Battles] SET [WinnerParticipantId] = 32 WHERE [Id] = 16;
UPDATE [Battles] SET [WinnerParticipantId] = 39 WHERE [Id] = 20;
UPDATE [Battles] SET [WinnerParticipantId] = 46 WHERE [Id] = 23;
INSERT INTO [BattleTurns] ([Number], [PlayerId], [SkillId], [BattleId], [CastAt]) VALUES
(1, 4, 1, 1, DATEADD(minute, -57540, @Now)),
(2, 11, 7, 1, DATEADD(minute, -57530, @Now)),
(3, 4, 7, 1, DATEADD(minute, -57520, @Now)),
(4, 11, 1, 1, DATEADD(minute, -57510, @Now)),
(5, 4, 3, 1, DATEADD(minute, -57500, @Now)),
(6, 11, 4, 1, DATEADD(minute, -57490, @Now)),
(7, 4, 2, 1, DATEADD(minute, -57480, @Now)),
(8, 11, 2, 1, DATEADD(minute, -57470, @Now)),
(1, 5, 1, 2, DATEADD(minute, -57510, @Now)),
(2, 10, 7, 2, DATEADD(minute, -57500, @Now)),
(3, 5, 8, 2, DATEADD(minute, -57490, @Now)),
(4, 10, 3, 2, DATEADD(minute, -57480, @Now)),
(5, 5, 2, 2, DATEADD(minute, -57470, @Now)),
(6, 10, 2, 2, DATEADD(minute, -57460, @Now)),
(7, 5, 3, 2, DATEADD(minute, -57450, @Now)),
(8, 10, 4, 2, DATEADD(minute, -57440, @Now)),
(1, 6, 10, 3, DATEADD(minute, -57480, @Now)),
(2, 9, 1, 3, DATEADD(minute, -57470, @Now)),
(3, 6, 2, 3, DATEADD(minute, -57460, @Now)),
(4, 9, 2, 3, DATEADD(minute, -57450, @Now)),
(5, 6, 13, 3, DATEADD(minute, -57440, @Now)),
(6, 9, 4, 3, DATEADD(minute, -57430, @Now)),
(7, 6, 4, 3, DATEADD(minute, -57420, @Now)),
(8, 9, 8, 3, DATEADD(minute, -57410, @Now)),
(1, 7, 2, 4, DATEADD(minute, -57450, @Now)),
(2, 8, 2, 4, DATEADD(minute, -57440, @Now)),
(3, 7, 1, 4, DATEADD(minute, -57430, @Now)),
(4, 8, 3, 4, DATEADD(minute, -57420, @Now)),
(5, 7, 7, 4, DATEADD(minute, -57410, @Now)),
(6, 8, 11, 4, DATEADD(minute, -57400, @Now)),
(7, 7, 4, 4, DATEADD(minute, -57390, @Now)),
(8, 8, 9, 4, DATEADD(minute, -57380, @Now)),
(1, 6, 13, 5, DATEADD(minute, -56100, @Now)),
(2, 11, 7, 5, DATEADD(minute, -56090, @Now)),
(3, 6, 4, 5, DATEADD(minute, -56080, @Now)),
(4, 11, 1, 5, DATEADD(minute, -56070, @Now)),
(5, 6, 10, 5, DATEADD(minute, -56060, @Now)),
(6, 11, 4, 5, DATEADD(minute, -56050, @Now)),
(7, 6, 2, 5, DATEADD(minute, -56040, @Now)),
(8, 11, 2, 5, DATEADD(minute, -56030, @Now)),
(1, 7, 7, 6, DATEADD(minute, -56070, @Now)),
(2, 10, 7, 6, DATEADD(minute, -56060, @Now)),
(3, 7, 4, 6, DATEADD(minute, -56050, @Now)),
(4, 10, 3, 6, DATEADD(minute, -56040, @Now)),
(5, 7, 2, 6, DATEADD(minute, -56030, @Now)),
(6, 10, 2, 6, DATEADD(minute, -56020, @Now)),
(7, 7, 1, 6, DATEADD(minute, -56010, @Now)),
(8, 10, 4, 6, DATEADD(minute, -56000, @Now)),
(1, 6, 10, 7, DATEADD(minute, -54660, @Now)),
(2, 10, 3, 7, DATEADD(minute, -54650, @Now)),
(3, 6, 2, 7, DATEADD(minute, -54640, @Now)),
(4, 10, 2, 7, DATEADD(minute, -54630, @Now)),
(5, 6, 13, 7, DATEADD(minute, -54620, @Now)),
(6, 10, 4, 7, DATEADD(minute, -54610, @Now)),
(7, 6, 4, 7, DATEADD(minute, -54600, @Now)),
(8, 10, 7, 7, DATEADD(minute, -54590, @Now)),
(1, 12, 2, 8, DATEADD(minute, -35940, @Now)),
(2, 16, 11, 8, DATEADD(minute, -35930, @Now)),
(3, 12, 9, 8, DATEADD(minute, -35920, @Now)),
(4, 16, 3, 8, DATEADD(minute, -35910, @Now)),
(5, 12, 3, 8, DATEADD(minute, -35900, @Now)),
(6, 16, 1, 8, DATEADD(minute, -35890, @Now)),
(7, 12, 1, 8, DATEADD(minute, -35880, @Now)),
(8, 16, 2, 8, DATEADD(minute, -35870, @Now)),
(1, 13, 12, 9, DATEADD(minute, -35910, @Now)),
(2, 14, 1, 9, DATEADD(minute, -35900, @Now)),
(3, 13, 3, 9, DATEADD(minute, -35890, @Now)),
(4, 14, 2, 9, DATEADD(minute, -35880, @Now)),
(5, 13, 4, 9, DATEADD(minute, -35870, @Now)),
(6, 14, 13, 9, DATEADD(minute, -35860, @Now)),
(7, 13, 8, 9, DATEADD(minute, -35850, @Now)),
(8, 14, 10, 9, DATEADD(minute, -35840, @Now)),
(1, 12, 3, 10, DATEADD(minute, -34500, @Now)),
(2, 14, 2, 10, DATEADD(minute, -34490, @Now)),
(3, 12, 1, 10, DATEADD(minute, -34480, @Now)),
(4, 14, 13, 10, DATEADD(minute, -34470, @Now)),
(5, 12, 2, 10, DATEADD(minute, -34460, @Now)),
(6, 14, 10, 10, DATEADD(minute, -34450, @Now)),
(7, 12, 9, 10, DATEADD(minute, -34440, @Now)),
(8, 14, 1, 10, DATEADD(minute, -34430, @Now)),
(1, 12, 1, 11, DATEADD(minute, -17220, @Now)),
(2, 17, 4, 11, DATEADD(minute, -17210, @Now)),
(1, 13, 12, 13, DATEADD(minute, -8580, @Now)),
(2, 9, 8, 13, DATEADD(minute, -8570, @Now)),
(1, 16, 1, 14, DATEADD(minute, -8550, @Now)),
(1, 10, 3, 15, DATEADD(minute, -5700, @Now)),
(2, 9, 12, 15, DATEADD(minute, -5690, @Now)),
(3, 10, 4, 15, DATEADD(minute, -5680, @Now)),
(4, 9, 4, 15, DATEADD(minute, -5670, @Now)),
(5, 10, 2, 15, DATEADD(minute, -5660, @Now)),
(6, 9, 8, 15, DATEADD(minute, -5650, @Now)),
(7, 10, 7, 15, DATEADD(minute, -5640, @Now)),
(8, 9, 1, 15, DATEADD(minute, -5630, @Now)),
(1, 7, 4, 16, DATEADD(minute, -5670, @Now)),
(2, 8, 4, 16, DATEADD(minute, -5660, @Now)),
(3, 7, 1, 16, DATEADD(minute, -5650, @Now)),
(4, 8, 3, 16, DATEADD(minute, -5640, @Now)),
(5, 7, 7, 16, DATEADD(minute, -5630, @Now)),
(6, 8, 11, 16, DATEADD(minute, -5620, @Now)),
(7, 7, 2, 16, DATEADD(minute, -5610, @Now)),
(8, 8, 2, 16, DATEADD(minute, -5600, @Now)),
(1, 12, 2, 17, DATEADD(minute, -4260, @Now)),
(2, 4, 7, 17, DATEADD(minute, -4250, @Now)),
(3, 12, 9, 17, DATEADD(minute, -4240, @Now)),
(4, 4, 3, 17, DATEADD(minute, -4230, @Now)),
(5, 12, 3, 17, DATEADD(minute, -4220, @Now)),
(1, 14, 10, 18, DATEADD(minute, -4230, @Now)),
(2, 16, 11, 18, DATEADD(minute, -4220, @Now)),
(1, 10, 3, 19, DATEADD(minute, -2820, @Now)),
(2, 8, 2, 19, DATEADD(minute, -2810, @Now)),
(3, 10, 4, 19, DATEADD(minute, -2800, @Now)),
(4, 8, 4, 19, DATEADD(minute, -2790, @Now)),
(5, 10, 2, 19, DATEADD(minute, -2780, @Now)),
(6, 8, 3, 19, DATEADD(minute, -2770, @Now)),
(7, 10, 7, 19, DATEADD(minute, -2760, @Now)),
(8, 8, 11, 19, DATEADD(minute, -2750, @Now)),
(1, 6, 1, 20, DATEADD(minute, -1380, @Now)),
(2, 5, 1, 20, DATEADD(minute, -1370, @Now)),
(3, 6, 2, 20, DATEADD(minute, -1360, @Now)),
(4, 5, 3, 20, DATEADD(minute, -1350, @Now)),
(5, 6, 13, 20, DATEADD(minute, -1340, @Now)),
(6, 5, 8, 20, DATEADD(minute, -1330, @Now)),
(7, 6, 4, 20, DATEADD(minute, -1320, @Now)),
(8, 5, 2, 20, DATEADD(minute, -1310, @Now)),
(1, 11, 7, 21, DATEADD(minute, -1350, @Now)),
(2, 4, 7, 21, DATEADD(minute, -1340, @Now)),
(3, 11, 4, 21, DATEADD(minute, -1330, @Now)),
(4, 4, 2, 21, DATEADD(minute, -1320, @Now)),
(5, 11, 2, 21, DATEADD(minute, -1310, @Now)),
(6, 4, 1, 21, DATEADD(minute, -1300, @Now)),
(7, 11, 1, 21, DATEADD(minute, -1290, @Now)),
(1, 12, 9, 22, DATEADD(minute, -1320, @Now)),
(2, 17, 4, 22, DATEADD(minute, -1310, @Now)),
(3, 12, 3, 22, DATEADD(minute, -1300, @Now)),
(4, 17, 7, 22, DATEADD(minute, -1290, @Now)),
(5, 12, 1, 22, DATEADD(minute, -1280, @Now)),
(6, 17, 1, 22, DATEADD(minute, -1270, @Now)),
(7, 12, 2, 22, DATEADD(minute, -1260, @Now)),
(8, 17, 2, 22, DATEADD(minute, -1250, @Now)),
(1, 14, 13, 23, DATEADD(minute, -1290, @Now)),
(2, 15, 7, 23, DATEADD(minute, -1280, @Now)),
(3, 14, 1, 23, DATEADD(minute, -1270, @Now)),
(4, 15, 1, 23, DATEADD(minute, -1260, @Now)),
(5, 14, 10, 23, DATEADD(minute, -1250, @Now)),
(6, 15, 2, 23, DATEADD(minute, -1240, @Now)),
(7, 14, 2, 23, DATEADD(minute, -1230, @Now)),
(8, 15, 11, 23, DATEADD(minute, -1220, @Now));
INSERT INTO [AuditLogs] ([OccurredAt], [EntityType], [EntityId], [Description], [ResponsibleUserId], [ResponsibleUser]) VALUES
(DATEADD(minute, -172799, @Now), N'Skill', 1, N'Se creó la skill ''SIXSEVEN''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -172798, @Now), N'Skill', 2, N'Se creó la skill ''AURASTARE''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -172797, @Now), N'Skill', 3, N'Se creó la skill ''TRALALERO''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -172796, @Now), N'Skill', 4, N'Se creó la skill ''MOONWALK''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -172795, @Now), N'Skill', 5, N'Se creó la skill ''HARLEMSHAKE''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -172794, @Now), N'Skill', 6, N'Se creó la skill ''DABBING''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -172793, @Now), N'Skill', 7, N'Se creó la skill ''GRIDDY''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -172792, @Now), N'Skill', 8, N'Se creó la skill ''BEATBOX''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -172791, @Now), N'Skill', 9, N'Se creó la skill ''RICKROLL''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -172790, @Now), N'Skill', 10, N'Se creó la skill ''CHILLGUY''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -158400, @Now), N'Skill', 4, N'Se modificó la skill: Dificultad: ''3'' → ''4''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -129589, @Now), N'Skill', 11, N'Se importó la skill ''BOMBARDIRO'' con el importador ''JSON''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -129588, @Now), N'Skill', 12, N'Se importó la skill ''TUNGSAHUR'' con el importador ''JSON''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -129587, @Now), N'Skill', 13, N'Se importó la skill ''MEWING'' con el importador ''JSON''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -115200, @Now), N'Skill', 5, N'Se cambió el estado de la skill: Activa → Inactiva.', 1, N'LuciaHerrera'),
(DATEADD(minute, -115194, @Now), N'Skill', 6, N'Se cambió el estado de la skill: Activa → Inactiva.', 1, N'LuciaHerrera'),
(DATEADD(minute, -85800, @Now), N'Tournament', 1, N'Se creó el torneo ''GRANFINAL26''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -84420, @Now), N'Tournament', 1, N'Se modificaron las skills obligatorias: ninguna → AURASTARE.', 3, N'SofiMendez'),
(DATEADD(minute, -57570, @Now), N'Tournament', 1, N'Se cambió el estado del torneo: Abierto → En curso.', 3, N'SofiMendez'),
(DATEADD(minute, -54480, @Now), N'Tournament', 1, N'Se cambió el estado del torneo: En curso → Finalizado.', 3, N'SofiMendez'),
(DATEADD(minute, -49800, @Now), N'Tournament', 2, N'Se creó el torneo ''SOLIDARIA26''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -35970, @Now), N'Tournament', 2, N'Se cambió el estado del torneo: Abierto → En curso.', 2, N'MartinPereira'),
(DATEADD(minute, -34320, @Now), N'Tournament', 2, N'Se cambió el estado del torneo: En curso → Finalizado.', 2, N'MartinPereira'),
(DATEADD(minute, -28200, @Now), N'Tournament', 3, N'Se creó el torneo ''COSTAAZUL''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -26820, @Now), N'Tournament', 3, N'Se modificaron las skills obligatorias: ninguna → TRALALERO.', 2, N'MartinPereira'),
(DATEADD(minute, -26700, @Now), N'Tournament', 3, N'Se modificó el torneo: Regla ELO: ''Estándar (#1)'' → ''Competitivo (#2)''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -19560, @Now), N'Tournament', 4, N'Se creó el torneo ''COPADELSUR''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -17250, @Now), N'Tournament', 3, N'Se cambió el estado del torneo: Abierto → En curso.', 2, N'MartinPereira'),
(DATEADD(minute, -16680, @Now), N'Tournament', 5, N'Se creó el torneo ''DESAFIO26''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -15720, @Now), N'Tournament', 3, N'Se cambió el estado del torneo: En curso → Cancelado.', 1, N'LuciaHerrera'),
(DATEADD(minute, -15300, @Now), N'Tournament', 5, N'Se modificaron las skills obligatorias: ninguna → MOONWALK.', 2, N'MartinPereira'),
(DATEADD(minute, -13800, @Now), N'Tournament', 6, N'Se creó el torneo ''LIGAJUEVES''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -12420, @Now), N'Tournament', 6, N'Se modificaron las skills obligatorias: ninguna → SIXSEVEN, AURASTARE.', 2, N'MartinPereira'),
(DATEADD(minute, -12360, @Now), N'Tournament', 7, N'Se creó el torneo ''ANIVERSARIO''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -10980, @Now), N'Tournament', 7, N'Se modificaron las skills obligatorias: ninguna → SIXSEVEN.', 2, N'MartinPereira'),
(DATEADD(minute, -8610, @Now), N'Tournament', 4, N'Se cambió el estado del torneo: Abierto → En curso.', 2, N'MartinPereira'),
(DATEADD(minute, -8040, @Now), N'Tournament', 8, N'Se creó el torneo ''TALENTOS26''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -7080, @Now), N'Tournament', 4, N'Se cambió el estado del torneo: En curso → Suspendido. Motivo: Corte de luz en la sede; se retoma cuando vuelva la energía.', 2, N'MartinPereira'),
(DATEADD(minute, -6660, @Now), N'Tournament', 8, N'Se modificaron las skills obligatorias: ninguna → SIXSEVEN, AURASTARE.', 2, N'MartinPereira'),
(DATEADD(minute, -6600, @Now), N'Tournament', 9, N'Se creó el torneo ''NOCTURNA26''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -5730, @Now), N'Tournament', 5, N'Se cambió el estado del torneo: Abierto → En curso.', 2, N'MartinPereira'),
(DATEADD(minute, -5160, @Now), N'Tournament', 10, N'Se creó el torneo ''RELAMPAGO''.', 1, N'LuciaHerrera'),
(DATEADD(minute, -4290, @Now), N'Tournament', 6, N'Se cambió el estado del torneo: Abierto → En curso.', 2, N'MartinPereira'),
(DATEADD(minute, -1410, @Now), N'Tournament', 7, N'Se cambió el estado del torneo: Abierto → En curso.', 2, N'MartinPereira');
COMMIT;
GO
