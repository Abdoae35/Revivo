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
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103152317_InitialCreate'
)
BEGIN
    CREATE TABLE [CarMakes] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_CarMakes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103152317_InitialCreate'
)
BEGIN
    CREATE TABLE [CarModels] (
        [Id] int NOT NULL IDENTITY,
        [CarMakeId] int NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_CarModels] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CarModels_CarMakes_CarMakeId] FOREIGN KEY ([CarMakeId]) REFERENCES [CarMakes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103152317_InitialCreate'
)
BEGIN
    CREATE TABLE [Vehicles] (
        [Id] int NOT NULL IDENTITY,
        [OwnerId] uniqueidentifier NOT NULL,
        [CarModelId] int NOT NULL,
        [Year] int NOT NULL,
        [CurrentMileageKm] int NOT NULL,
        [Nickname] nvarchar(100) NULL,
        [ImageUrl] nvarchar(2048) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Vehicles] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Vehicles_CurrentMileageKm] CHECK ([CurrentMileageKm] >= 0),
        CONSTRAINT [CK_Vehicles_Year] CHECK ([Year] >= 1886 AND [Year] <= YEAR(GETUTCDATE()) + 1),
        CONSTRAINT [FK_Vehicles_CarModels_CarModelId] FOREIGN KEY ([CarModelId]) REFERENCES [CarModels] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103152317_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CarMakes_Name] ON [CarMakes] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103152317_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CarModels_CarMakeId_Name] ON [CarModels] ([CarMakeId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103152317_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Vehicles_CarModelId] ON [Vehicles] ([CarModelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103152317_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Vehicles_OwnerId] ON [Vehicles] ([OwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103152317_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261103152317_InitialCreate', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] uniqueidentifier NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103154622_AddIdentity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261103154622_AddIdentity', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103155646_AddUserName'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [Name] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103155646_AddUserName'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261103155646_AddUserName', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103165755_AddCarModelYears'
)
BEGIN
    ALTER TABLE [CarModels] ADD [YearEnd] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103165755_AddCarModelYears'
)
BEGIN
    ALTER TABLE [CarModels] ADD [YearStart] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103165755_AddCarModelYears'
)
BEGIN
    EXEC(N'ALTER TABLE [CarModels] ADD CONSTRAINT [CK_CarModels_Years] CHECK (([YearStart] IS NULL OR [YearStart] >= 1886) AND ([YearEnd] IS NULL OR [YearEnd] >= [YearStart]))');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103165755_AddCarModelYears'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261103165755_AddCarModelYears', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104180956_AddMaintenanceTracking'
)
BEGIN
    CREATE TABLE [MaintenanceCategories] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        CONSTRAINT [PK_MaintenanceCategories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104180956_AddMaintenanceTracking'
)
BEGIN
    CREATE TABLE [MaintenanceItems] (
        [Id] int NOT NULL IDENTITY,
        [MaintenanceCategoryId] int NOT NULL,
        [Name] nvarchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
        CONSTRAINT [PK_MaintenanceItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MaintenanceItems_MaintenanceCategories_MaintenanceCategoryId] FOREIGN KEY ([MaintenanceCategoryId]) REFERENCES [MaintenanceCategories] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104180956_AddMaintenanceTracking'
)
BEGIN
    CREATE TABLE [MaintenanceRecords] (
        [Id] int NOT NULL IDENTITY,
        [VehicleId] int NOT NULL,
        [MaintenanceItemId] int NOT NULL,
        [MaintenanceDate] date NOT NULL,
        [MileageKm] int NOT NULL,
        [CostEgp] decimal(18,2) NOT NULL,
        [Notes] nvarchar(2000) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_MaintenanceRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_MaintenanceRecords_CostEgp] CHECK ([CostEgp] >= 0),
        CONSTRAINT [CK_MaintenanceRecords_MaintenanceDate] CHECK ([MaintenanceDate] >= '1886-01-01' AND [MaintenanceDate] <= CONVERT(date, GETUTCDATE())),
        CONSTRAINT [CK_MaintenanceRecords_MileageKm] CHECK ([MileageKm] >= 0),
        CONSTRAINT [FK_MaintenanceRecords_MaintenanceItems_MaintenanceItemId] FOREIGN KEY ([MaintenanceItemId]) REFERENCES [MaintenanceItems] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceRecords_Vehicles_VehicleId] FOREIGN KEY ([VehicleId]) REFERENCES [Vehicles] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104180956_AddMaintenanceTracking'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenanceCategories_Name] ON [MaintenanceCategories] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104180956_AddMaintenanceTracking'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenanceItems_MaintenanceCategoryId_Name] ON [MaintenanceItems] ([MaintenanceCategoryId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104180956_AddMaintenanceTracking'
)
BEGIN
    CREATE INDEX [IX_MaintenanceRecords_MaintenanceItemId] ON [MaintenanceRecords] ([MaintenanceItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104180956_AddMaintenanceTracking'
)
BEGIN
    CREATE INDEX [IX_MaintenanceRecords_VehicleId_MaintenanceDate_CreatedAt_Id] ON [MaintenanceRecords] ([VehicleId], [MaintenanceDate] DESC, [CreatedAt] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104180956_AddMaintenanceTracking'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261104180956_AddMaintenanceTracking', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104183343_AddPeriodicMaintenanceSchedules'
)
BEGIN
    CREATE TABLE [MaintenanceSchedules] (
        [Id] int NOT NULL IDENTITY,
        [VehicleId] int NOT NULL,
        [MaintenanceItemId] int NOT NULL,
        [IntervalKm] int NULL,
        [IntervalMonths] int NULL,
        [WarningKm] int NOT NULL,
        [WarningDays] int NOT NULL,
        CONSTRAINT [PK_MaintenanceSchedules] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_MaintenanceSchedules_IntervalKm] CHECK ([IntervalKm] IS NULL OR [IntervalKm] > 0),
        CONSTRAINT [CK_MaintenanceSchedules_IntervalMonths] CHECK ([IntervalMonths] IS NULL OR [IntervalMonths] BETWEEN 1 AND 1200),
        CONSTRAINT [CK_MaintenanceSchedules_WarningDays] CHECK ([WarningDays] >= 0),
        CONSTRAINT [CK_MaintenanceSchedules_WarningKm] CHECK ([WarningKm] >= 0),
        CONSTRAINT [FK_MaintenanceSchedules_MaintenanceItems_MaintenanceItemId] FOREIGN KEY ([MaintenanceItemId]) REFERENCES [MaintenanceItems] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceSchedules_Vehicles_VehicleId] FOREIGN KEY ([VehicleId]) REFERENCES [Vehicles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104183343_AddPeriodicMaintenanceSchedules'
)
BEGIN
    CREATE INDEX [IX_MaintenanceSchedules_MaintenanceItemId] ON [MaintenanceSchedules] ([MaintenanceItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104183343_AddPeriodicMaintenanceSchedules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenanceSchedules_VehicleId_MaintenanceItemId] ON [MaintenanceSchedules] ([VehicleId], [MaintenanceItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104183343_AddPeriodicMaintenanceSchedules'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261104183343_AddPeriodicMaintenanceSchedules', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104234502_AddMaintenanceWarranties'
)
BEGIN
    CREATE TABLE [MaintenanceWarranties] (
        [MaintenanceRecordId] int NOT NULL,
        [DurationMonths] int NOT NULL,
        [StartDate] date NOT NULL,
        [WarningDays] int NOT NULL,
        [Provider] nvarchar(150) NULL,
        [Brand] nvarchar(150) NULL,
        [Notes] nvarchar(2000) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_MaintenanceWarranties] PRIMARY KEY ([MaintenanceRecordId]),
        CONSTRAINT [CK_MaintenanceWarranties_DurationMonths] CHECK ([DurationMonths] BETWEEN 1 AND 1200),
        CONSTRAINT [CK_MaintenanceWarranties_StartDate] CHECK ([StartDate] >= '1886-01-01' AND [StartDate] <= CONVERT(date, GETUTCDATE())),
        CONSTRAINT [CK_MaintenanceWarranties_WarningDays] CHECK ([WarningDays] >= 0),
        CONSTRAINT [FK_MaintenanceWarranties_MaintenanceRecords_MaintenanceRecordId] FOREIGN KEY ([MaintenanceRecordId]) REFERENCES [MaintenanceRecords] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261104234502_AddMaintenanceWarranties'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261104234502_AddMaintenanceWarranties', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115132509_AddOdometerReadings'
)
BEGIN
    CREATE TABLE [OdometerReadings] (
        [Id] int NOT NULL IDENTITY,
        [VehicleId] int NOT NULL,
        [MileageKm] int NOT NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedByUserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_OdometerReadings] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_OdometerReadings_MileageKm] CHECK ([MileageKm] >= 0),
        CONSTRAINT [FK_OdometerReadings_Vehicles_VehicleId] FOREIGN KEY ([VehicleId]) REFERENCES [Vehicles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115132509_AddOdometerReadings'
)
BEGIN
    CREATE INDEX [IX_OdometerReadings_VehicleId_RecordedAt_Id] ON [OdometerReadings] ([VehicleId], [RecordedAt] DESC, [Id] DESC);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115132509_AddOdometerReadings'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261115132509_AddOdometerReadings', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115135625_AddNotificationSettings'
)
BEGIN
    CREATE TABLE [NotificationSettings] (
        [Id] int NOT NULL IDENTITY,
        [VehicleId] int NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [WeeklyReminderEnabled] bit NOT NULL,
        [ReminderDayOfWeek] int NOT NULL,
        [ReminderTime] time NOT NULL,
        [TimeZoneId] nvarchar(100) NOT NULL,
        [MaintenanceAlertsEnabled] bit NOT NULL,
        [WarrantyAlertsEnabled] bit NOT NULL,
        CONSTRAINT [PK_NotificationSettings] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_NotificationSettings_ReminderDayOfWeek] CHECK ([ReminderDayOfWeek] BETWEEN 0 AND 6),
        CONSTRAINT [FK_NotificationSettings_Vehicles_VehicleId] FOREIGN KEY ([VehicleId]) REFERENCES [Vehicles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115135625_AddNotificationSettings'
)
BEGIN
    CREATE UNIQUE INDEX [IX_NotificationSettings_UserId_VehicleId] ON [NotificationSettings] ([UserId], [VehicleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115135625_AddNotificationSettings'
)
BEGIN
    CREATE INDEX [IX_NotificationSettings_VehicleId] ON [NotificationSettings] ([VehicleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115135625_AddNotificationSettings'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261115135625_AddNotificationSettings', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115145958_AddVehicleShares'
)
BEGIN
    CREATE TABLE [VehicleShares] (
        [Id] int NOT NULL IDENTITY,
        [VehicleId] int NOT NULL,
        [InvitedUserId] uniqueidentifier NOT NULL,
        [InvitedByUserId] uniqueidentifier NOT NULL,
        [Status] nvarchar(16) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [RespondedAt] datetimeoffset NULL,
        CONSTRAINT [PK_VehicleShares] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VehicleShares_AspNetUsers_InvitedByUserId] FOREIGN KEY ([InvitedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VehicleShares_AspNetUsers_InvitedUserId] FOREIGN KEY ([InvitedUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VehicleShares_Vehicles_VehicleId] FOREIGN KEY ([VehicleId]) REFERENCES [Vehicles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115145958_AddVehicleShares'
)
BEGIN
    CREATE INDEX [IX_VehicleShares_InvitedByUserId] ON [VehicleShares] ([InvitedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115145958_AddVehicleShares'
)
BEGIN
    CREATE INDEX [IX_VehicleShares_InvitedUserId_Status] ON [VehicleShares] ([InvitedUserId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115145958_AddVehicleShares'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_VehicleShares_VehicleId_InvitedUserId] ON [VehicleShares] ([VehicleId], [InvitedUserId]) WHERE [Status] IN (N''Pending'', N''Accepted'')');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261115145958_AddVehicleShares'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261115145958_AddVehicleShares', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129141025_AddOdometerStreakMetadata'
)
BEGIN
    ALTER TABLE [OdometerReadings] ADD [PreviousMileageKm] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129141025_AddOdometerStreakMetadata'
)
BEGIN
    ALTER TABLE [OdometerReadings] ADD [Source] nvarchar(32) NOT NULL DEFAULT N'Manual';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129141025_AddOdometerStreakMetadata'
)
BEGIN
    EXEC(N'ALTER TABLE [OdometerReadings] ADD CONSTRAINT [CK_OdometerReadings_PreviousMileageKm] CHECK ([PreviousMileageKm] IS NULL OR [PreviousMileageKm] >= 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261129141025_AddOdometerStreakMetadata'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261129141025_AddOdometerStreakMetadata', N'10.0.14');
END;

COMMIT;
GO

