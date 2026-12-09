-- Goes to: src/Migrations/Scripts/2026120703_Identity.sql, written by scripts/scaffold.mjs unless --no-auth. Replace: nothing.
-- BR-12, BR-15 to BR-17: the tables of the sign-in, as their EF mappings expect them: the users, the challenges (the hashes of
-- the code and the token, never the values), the sessions (the hash of the token, created, last used, expires, revoked) and
-- the count of requests per address. Named yyyyMMddNN_Description.sql with the next prefix, and never edited once merged.

CREATE TABLE dbo.Users
(
    Id uniqueidentifier NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Name nvarchar(200) NOT NULL,
    Email nvarchar(320) NOT NULL,
    NormalizedEmail nvarchar(320) NOT NULL CONSTRAINT UQ_Users_NormalizedEmail UNIQUE
);

CREATE TABLE dbo.SignInChallenges
(
    Id uniqueidentifier NOT NULL CONSTRAINT PK_SignInChallenges PRIMARY KEY,
    NormalizedEmail nvarchar(320) NOT NULL,
    CodeHash char(64) NOT NULL,
    TokenHash char(64) NOT NULL CONSTRAINT UQ_SignInChallenges_TokenHash UNIQUE,
    CreatedAt datetimeoffset(7) NOT NULL,
    ExpiresAt datetimeoffset(7) NOT NULL,
    Attempts int NOT NULL,
    UsedAt datetimeoffset(7) NULL,
    EndedAt datetimeoffset(7) NULL
);

CREATE INDEX IX_SignInChallenges_NormalizedEmail ON dbo.SignInChallenges (NormalizedEmail, CreatedAt);

CREATE TABLE dbo.Sessions
(
    Id uniqueidentifier NOT NULL CONSTRAINT PK_Sessions PRIMARY KEY,
    UserId uniqueidentifier NOT NULL CONSTRAINT FK_Sessions_Users REFERENCES dbo.Users (Id),
    TokenHash char(64) NOT NULL CONSTRAINT UQ_Sessions_TokenHash UNIQUE,
    CreatedAt datetimeoffset(7) NOT NULL,
    LastUsedAt datetimeoffset(7) NOT NULL,
    ExpiresAt datetimeoffset(7) NOT NULL,
    RevokedAt datetimeoffset(7) NULL
);

CREATE INDEX IX_Sessions_UserId ON dbo.Sessions (UserId);

CREATE TABLE dbo.SignInRequestEntries
(
    Id uniqueidentifier NOT NULL CONSTRAINT PK_SignInRequestEntries PRIMARY KEY,
    NormalizedEmail nvarchar(320) NOT NULL,
    RequestedAt datetimeoffset(7) NOT NULL
);

CREATE INDEX IX_SignInRequestEntries_NormalizedEmail ON dbo.SignInRequestEntries (NormalizedEmail, RequestedAt);
