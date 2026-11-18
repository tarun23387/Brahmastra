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
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [Districts] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(5) NOT NULL,
        [NameHi] nvarchar(100) NOT NULL,
        [NameEn] nvarchar(100) NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NULL,
        [UpdatedOn] datetime2 NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Districts] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [FinancialYears] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(9) NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NOT NULL,
        [IsCurrent] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NULL,
        [UpdatedOn] datetime2 NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_FinancialYears] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [Vendors] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(200) NOT NULL,
        [Gstin] nvarchar(15) NULL,
        [Pan] nvarchar(10) NULL,
        [ContactPerson] nvarchar(150) NULL,
        [Mobile] nvarchar(15) NULL,
        [Email] nvarchar(150) NULL,
        [Address] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NULL,
        [UpdatedOn] datetime2 NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Vendors] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [Facilities] (
        [Id] int NOT NULL IDENTITY,
        [DistrictId] int NOT NULL,
        [DdoCode] nvarchar(10) NOT NULL,
        [OfficerType] int NOT NULL,
        [OfficerDesignation] nvarchar(200) NULL,
        [NameHi] nvarchar(300) NOT NULL,
        [NameEn] nvarchar(300) NULL,
        [ContactMobile] nvarchar(15) NULL,
        [ContactEmail] nvarchar(150) NULL,
        [IsActive] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NULL,
        [UpdatedOn] datetime2 NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Facilities] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Facilities_Districts_DistrictId] FOREIGN KEY ([DistrictId]) REFERENCES [Districts] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [SanctionLetters] (
        [Id] int NOT NULL IDENTITY,
        [FinancialYearId] int NOT NULL,
        [LetterNo] nvarchar(100) NOT NULL,
        [LetterDate] date NOT NULL,
        [Quarter] int NOT NULL,
        [Subject] nvarchar(1000) NULL,
        [GoReference] nvarchar(300) NULL,
        [DirectorateReference] nvarchar(300) NULL,
        [GrantNo] nvarchar(10) NULL,
        [HeadOfAccount] nvarchar(50) NULL,
        [StandardItem] nvarchar(50) NULL,
        [Scheme] nvarchar(200) NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [SignedBy] nvarchar(200) NULL,
        [AttachmentFileName] nvarchar(300) NULL,
        [AttachmentStoredName] nvarchar(300) NULL,
        [Remarks] nvarchar(1000) NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NULL,
        [UpdatedOn] datetime2 NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_SanctionLetters] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SanctionLetters_FinancialYears_FinancialYearId] FOREIGN KEY ([FinancialYearId]) REFERENCES [FinancialYears] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [IsActive] bit NOT NULL,
        [FacilityId] int NULL,
        [VendorId] int NULL,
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
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUsers_Facilities_FacilityId] FOREIGN KEY ([FacilityId]) REFERENCES [Facilities] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AspNetUsers_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [VendorContracts] (
        [Id] int NOT NULL IDENTITY,
        [VendorId] int NOT NULL,
        [FacilityId] int NOT NULL,
        [Service] int NOT NULL,
        [ContractNo] nvarchar(100) NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NULL,
        [MonthlyValue] decimal(18,2) NULL,
        [IsActive] bit NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NULL,
        [UpdatedOn] datetime2 NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_VendorContracts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VendorContracts_Facilities_FacilityId] FOREIGN KEY ([FacilityId]) REFERENCES [Facilities] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VendorContracts_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [Allotments] (
        [Id] int NOT NULL IDENTITY,
        [SanctionLetterId] int NOT NULL,
        [FacilityId] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [ClaimantReference] nvarchar(300) NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NULL,
        [UpdatedOn] datetime2 NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_Allotments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Allotments_Facilities_FacilityId] FOREIGN KEY ([FacilityId]) REFERENCES [Facilities] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Allotments_SanctionLetters_SanctionLetterId] FOREIGN KEY ([SanctionLetterId]) REFERENCES [SanctionLetters] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [SanctionLetterServices] (
        [SanctionLetterId] int NOT NULL,
        [Service] int NOT NULL,
        CONSTRAINT [PK_SanctionLetterServices] PRIMARY KEY ([SanctionLetterId], [Service]),
        CONSTRAINT [FK_SanctionLetterServices_SanctionLetters_SanctionLetterId] FOREIGN KEY ([SanctionLetterId]) REFERENCES [SanctionLetters] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [VendorStatements] (
        [Id] int NOT NULL IDENTITY,
        [VendorContractId] int NOT NULL,
        [FinancialYearId] int NOT NULL,
        [BillMonth] date NOT NULL,
        [BillNo] nvarchar(100) NULL,
        [BillSubmittedOn] date NULL,
        [BillAmount] decimal(18,2) NOT NULL,
        [AmountReceived] decimal(18,2) NOT NULL,
        [LastReceivedOn] date NULL,
        [Remarks] nvarchar(500) NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NULL,
        [UpdatedOn] datetime2 NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_VendorStatements] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VendorStatements_FinancialYears_FinancialYearId] FOREIGN KEY ([FinancialYearId]) REFERENCES [FinancialYears] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VendorStatements_VendorContracts_VendorContractId] FOREIGN KEY ([VendorContractId]) REFERENCES [VendorContracts] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE TABLE [FacilityPayments] (
        [Id] int NOT NULL IDENTITY,
        [AllotmentId] int NOT NULL,
        [VendorContractId] int NOT NULL,
        [BillMonth] date NOT NULL,
        [VendorBillNo] nvarchar(100) NULL,
        [BillAmount] decimal(18,2) NOT NULL,
        [PaidAmount] decimal(18,2) NOT NULL,
        [TdsAmount] decimal(18,2) NOT NULL,
        [PenaltyAmount] decimal(18,2) NOT NULL,
        [PaymentDate] date NOT NULL,
        [PaymentMode] int NOT NULL,
        [TransactionRef] nvarchar(100) NULL,
        [Remarks] nvarchar(500) NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NULL,
        [UpdatedOn] datetime2 NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_FacilityPayments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FacilityPayments_Allotments_AllotmentId] FOREIGN KEY ([AllotmentId]) REFERENCES [Allotments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FacilityPayments_VendorContracts_VendorContractId] FOREIGN KEY ([VendorContractId]) REFERENCES [VendorContracts] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Allotments_FacilityId] ON [Allotments] ([FacilityId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Allotments_SanctionLetterId_FacilityId] ON [Allotments] ([SanctionLetterId], [FacilityId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUsers_FacilityId] ON [AspNetUsers] ([FacilityId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUsers_VendorId] ON [AspNetUsers] ([VendorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Districts_Code] ON [Districts] ([Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Facilities_DistrictId_DdoCode] ON [Facilities] ([DistrictId], [DdoCode]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_FacilityPayments_AllotmentId] ON [FacilityPayments] ([AllotmentId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_FacilityPayments_BillMonth] ON [FacilityPayments] ([BillMonth]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_FacilityPayments_VendorContractId] ON [FacilityPayments] ([VendorContractId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinancialYears_Name] ON [FinancialYears] ([Name]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SanctionLetters_FinancialYearId_LetterNo] ON [SanctionLetters] ([FinancialYearId], [LetterNo]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VendorContracts_FacilityId] ON [VendorContracts] ([FacilityId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VendorContracts_VendorId] ON [VendorContracts] ([VendorId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VendorStatements_FinancialYearId] ON [VendorStatements] ([FinancialYearId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_VendorStatements_VendorContractId_BillMonth] ON [VendorStatements] ([VendorContractId], [BillMonth]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118111712_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118111712_InitialCreate', N'8.0.11');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118115419_MonthlyReturns'
)
BEGIN
    CREATE TABLE [MonthlyReturns] (
        [Id] int NOT NULL IDENTITY,
        [FacilityId] int NOT NULL,
        [FinancialYearId] int NOT NULL,
        [Month] date NOT NULL,
        [IsLocked] bit NOT NULL,
        [SubmittedOn] datetime2 NULL,
        [SubmittedBy] nvarchar(100) NULL,
        [PaymentCount] int NOT NULL,
        [MonthPaid] decimal(18,2) NOT NULL,
        [CumulativePaid] decimal(18,2) NOT NULL,
        [AllottedAsOn] decimal(18,2) NOT NULL,
        [Remarks] nvarchar(500) NULL,
        [UnlockedOn] datetime2 NULL,
        [UnlockedBy] nvarchar(100) NULL,
        [UnlockReason] nvarchar(500) NULL,
        [UnlockCount] int NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [CreatedBy] nvarchar(100) NULL,
        [UpdatedOn] datetime2 NULL,
        [UpdatedBy] nvarchar(100) NULL,
        CONSTRAINT [PK_MonthlyReturns] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MonthlyReturns_Facilities_FacilityId] FOREIGN KEY ([FacilityId]) REFERENCES [Facilities] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MonthlyReturns_FinancialYears_FinancialYearId] FOREIGN KEY ([FinancialYearId]) REFERENCES [FinancialYears] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118115419_MonthlyReturns'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MonthlyReturns_FacilityId_Month] ON [MonthlyReturns] ([FacilityId], [Month]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118115419_MonthlyReturns'
)
BEGIN
    CREATE INDEX [IX_MonthlyReturns_FinancialYearId] ON [MonthlyReturns] ([FinancialYearId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261118115419_MonthlyReturns'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261118115419_MonthlyReturns', N'8.0.11');
END;
GO

COMMIT;
GO

