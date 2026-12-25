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
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE TABLE [Experience] (
        [Id] int NOT NULL IDENTITY,
        [CompanyName] nvarchar(100) NOT NULL,
        [DisplayName] nvarchar(100) NOT NULL,
        [JobTitle] nvarchar(100) NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NULL,
        [Summary] nvarchar(1000) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [UpdatedAt] datetime2(0) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Experience] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Experience_Dates] CHECK ([EndDate] IS NULL OR [EndDate] >= [StartDate])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE TABLE [Profile] (
        [Id] int NOT NULL,
        [FullName] nvarchar(50) NOT NULL,
        [Headline] nvarchar(100) NOT NULL,
        [Summary] nvarchar(1000) NOT NULL,
        [Email] nvarchar(254) NULL,
        [Phone] nvarchar(30) NULL,
        [Location] nvarchar(50) NULL,
        [GitHubUrl] nvarchar(300) NULL,
        [LinkedInUrl] nvarchar(300) NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [UpdatedAt] datetime2(0) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Profile] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Profile_Singleton] CHECK ([Id] = 1)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE TABLE [SkillCategory] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(50) NOT NULL,
        [SortOrder] int NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [UpdatedAt] datetime2(0) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SkillCategory] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE TABLE [ExperienceAchievement] (
        [Id] int NOT NULL IDENTITY,
        [ExperienceId] int NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [SortOrder] int NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [UpdatedAt] datetime2(0) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ExperienceAchievement] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ExperienceAchievement_Experience_ExperienceId] FOREIGN KEY ([ExperienceId]) REFERENCES [Experience] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE TABLE [Project] (
        [Id] int NOT NULL IDENTITY,
        [Slug] varchar(100) NOT NULL,
        [Title] nvarchar(100) NOT NULL,
        [ClientName] nvarchar(100) NULL,
        [Role] nvarchar(100) NOT NULL,
        [Summary] nvarchar(300) NOT NULL,
        [Problem] nvarchar(2000) NOT NULL,
        [Solution] nvarchar(2000) NOT NULL,
        [Result] nvarchar(2000) NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NULL,
        [IsFeatured] bit NOT NULL,
        [RepoUrl] nvarchar(300) NULL,
        [DemoUrl] nvarchar(300) NULL,
        [ExperienceId] int NULL,
        [SortOrder] int NOT NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [UpdatedAt] datetime2(0) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Project] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Project_Dates] CHECK ([EndDate] IS NULL OR [EndDate] >= [StartDate]),
        CONSTRAINT [FK_Project_Experience_ExperienceId] FOREIGN KEY ([ExperienceId]) REFERENCES [Experience] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE TABLE [Skill] (
        [Id] int NOT NULL IDENTITY,
        [CategoryId] int NOT NULL,
        [Name] nvarchar(50) NOT NULL,
        [Level] tinyint NOT NULL,
        [StartedYear] smallint NULL,
        [SortOrder] int NOT NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [UpdatedAt] datetime2(0) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Skill] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Skill_Level] CHECK ([Level] IN (1, 2, 3)),
        CONSTRAINT [FK_Skill_SkillCategory_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [SkillCategory] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE TABLE [ProfileHighlight] (
        [Id] int NOT NULL IDENTITY,
        [Type] tinyint NOT NULL,
        [Title] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [ProjectId] int NULL,
        [SortOrder] int NOT NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [UpdatedAt] datetime2(0) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ProfileHighlight] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ProfileHighlight_Type] CHECK ([Type] IN (1, 2, 3)),
        CONSTRAINT [FK_ProfileHighlight_Project_ProjectId] FOREIGN KEY ([ProjectId]) REFERENCES [Project] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE TABLE [ProjectSkill] (
        [ProjectId] int NOT NULL,
        [SkillId] int NOT NULL,
        [EvidenceNote] nvarchar(300) NULL,
        CONSTRAINT [PK_ProjectSkill] PRIMARY KEY ([ProjectId], [SkillId]),
        CONSTRAINT [FK_ProjectSkill_Project_ProjectId] FOREIGN KEY ([ProjectId]) REFERENCES [Project] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ProjectSkill_Skill_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Skill] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExperienceAchievement_ExperienceId] ON [ExperienceAchievement] ([ExperienceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ProfileHighlight_ProjectId] ON [ProfileHighlight] ([ProjectId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Project_ExperienceId] ON [Project] ([ExperienceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Project_Slug] ON [Project] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ProjectSkill_SkillId] ON [ProjectSkill] ([SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Skill_CategoryId] ON [Skill] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Skill_Name] ON [Skill] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SkillCategory_Name] ON [SkillCategory] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065543_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225065543_InitialCreate', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065557_AddPublicViews'
)
BEGIN
    IF SCHEMA_ID(N'pub') IS NULL EXEC(N'CREATE SCHEMA [pub];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065557_AddPublicViews'
)
BEGIN
    EXEC (N'CREATE VIEW pub.Profile AS
    SELECT FullName, Headline, Summary, Location, GitHubUrl, LinkedInUrl
    FROM dbo.Profile');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065557_AddPublicViews'
)
BEGIN
    EXEC (N'CREATE VIEW pub.ProfileHighlight AS
    SELECT h.Id, h.Type, h.Title, h.Description,
           p.Slug AS ProjectSlug, p.Title AS ProjectTitle, h.SortOrder
    FROM dbo.ProfileHighlight AS h
    LEFT JOIN dbo.Project AS p ON p.Id = h.ProjectId AND p.IsPublished = 1
    WHERE h.IsPublished = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065557_AddPublicViews'
)
BEGIN
    EXEC (N'CREATE VIEW pub.Experience AS
    SELECT Id, DisplayName, JobTitle, StartDate, EndDate, Summary, SortOrder
    FROM dbo.Experience
    WHERE IsPublished = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065557_AddPublicViews'
)
BEGIN
    EXEC (N'CREATE VIEW pub.ExperienceAchievement AS
    SELECT a.Id, a.ExperienceId, a.Description, a.SortOrder
    FROM dbo.ExperienceAchievement AS a
    INNER JOIN dbo.Experience AS e ON e.Id = a.ExperienceId
    WHERE e.IsPublished = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065557_AddPublicViews'
)
BEGIN
    EXEC (N'CREATE VIEW pub.Project AS
    SELECT p.Id, p.Slug, p.Title, p.Role, p.Summary, p.Problem, p.Solution, p.Result,
           p.StartDate, p.EndDate, p.IsFeatured, p.RepoUrl, p.DemoUrl,
           e.Id AS ExperienceId, p.SortOrder
    FROM dbo.Project AS p
    LEFT JOIN dbo.Experience AS e ON e.Id = p.ExperienceId AND e.IsPublished = 1
    WHERE p.IsPublished = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065557_AddPublicViews'
)
BEGIN
    EXEC (N'CREATE VIEW pub.Skill AS
    SELECT s.Id, s.Name, c.Name AS CategoryName, c.SortOrder AS CategorySortOrder,
           s.Level, s.StartedYear, s.SortOrder
    FROM dbo.Skill AS s
    INNER JOIN dbo.SkillCategory AS c ON c.Id = s.CategoryId
    WHERE s.IsPublished = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065557_AddPublicViews'
)
BEGIN
    EXEC (N'CREATE VIEW pub.ProjectSkill AS
    SELECT ps.ProjectId, ps.SkillId, ps.EvidenceNote
    FROM dbo.ProjectSkill AS ps
    INNER JOIN dbo.Project AS p ON p.Id = ps.ProjectId
    INNER JOIN dbo.Skill AS s ON s.Id = ps.SkillId
    WHERE p.IsPublished = 1 AND s.IsPublished = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065557_AddPublicViews'
)
BEGIN
    CREATE ROLE public_reader;
    GRANT SELECT ON SCHEMA::pub TO public_reader;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225065557_AddPublicViews'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225065557_AddPublicViews', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225071057_AddIdentity'
)
BEGIN
    IF SCHEMA_ID(N'auth') IS NULL EXEC(N'CREATE SCHEMA [auth];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225071057_AddIdentity'
)
BEGIN
    CREATE TABLE [auth].[User] (
        [Id] nvarchar(450) NOT NULL,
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
        CONSTRAINT [PK_User] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225071057_AddIdentity'
)
BEGIN
    CREATE TABLE [auth].[UserClaim] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_UserClaim] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserClaim_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [auth].[User] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225071057_AddIdentity'
)
BEGIN
    CREATE TABLE [auth].[UserLogin] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_UserLogin] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_UserLogin_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [auth].[User] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225071057_AddIdentity'
)
BEGIN
    CREATE TABLE [auth].[UserToken] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_UserToken] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_UserToken_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [auth].[User] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225071057_AddIdentity'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [auth].[User] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225071057_AddIdentity'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [auth].[User] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225071057_AddIdentity'
)
BEGIN
    CREATE INDEX [IX_UserClaim_UserId] ON [auth].[UserClaim] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225071057_AddIdentity'
)
BEGIN
    CREATE INDEX [IX_UserLogin_UserId] ON [auth].[UserLogin] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225071057_AddIdentity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225071057_AddIdentity', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225072321_AddQualifications'
)
BEGIN
    CREATE TABLE [Certification] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Issuer] nvarchar(100) NOT NULL,
        [IssuedDate] date NOT NULL,
        [ExpiryDate] date NULL,
        [CredentialUrl] nvarchar(300) NULL,
        [SortOrder] int NOT NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [UpdatedAt] datetime2(0) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Certification] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Certification_Dates] CHECK ([ExpiryDate] IS NULL OR [ExpiryDate] >= [IssuedDate])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225072321_AddQualifications'
)
BEGIN
    CREATE TABLE [Education] (
        [Id] int NOT NULL IDENTITY,
        [School] nvarchar(100) NOT NULL,
        [Major] nvarchar(100) NOT NULL,
        [Degree] nvarchar(50) NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NULL,
        [SortOrder] int NOT NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [UpdatedAt] datetime2(0) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Education] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Education_Dates] CHECK ([EndDate] IS NULL OR [EndDate] >= [StartDate])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225072321_AddQualifications'
)
BEGIN
    CREATE TABLE [LanguageSkill] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(50) NOT NULL,
        [Level] nvarchar(100) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsPublished] bit NOT NULL,
        [CreatedAt] datetime2(0) NOT NULL,
        [UpdatedAt] datetime2(0) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_LanguageSkill] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225072321_AddQualifications'
)
BEGIN
    CREATE UNIQUE INDEX [IX_LanguageSkill_Name] ON [LanguageSkill] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225072321_AddQualifications'
)
BEGIN
    EXEC (N'CREATE VIEW pub.Education AS
    SELECT Id, School, Major, Degree, StartDate, EndDate, SortOrder
    FROM dbo.Education
    WHERE IsPublished = 1');

    EXEC (N'CREATE VIEW pub.Certification AS
    SELECT Id, Name, Issuer, IssuedDate, ExpiryDate, CredentialUrl, SortOrder
    FROM dbo.Certification
    WHERE IsPublished = 1');

    EXEC (N'CREATE VIEW pub.LanguageSkill AS
    SELECT Id, Name, Level, SortOrder
    FROM dbo.LanguageSkill
    WHERE IsPublished = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261225072321_AddQualifications'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261225072321_AddQualifications', N'10.0.16');
END;

COMMIT;
GO

