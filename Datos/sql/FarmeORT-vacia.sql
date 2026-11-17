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
