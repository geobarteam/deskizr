-- Roadmap item P-004, DEV-6: the sessions of the API's sign-in, the port's own table in a schema of its own beside the original's
-- (dbo, notifications), so that an existing TicketDesk 2.5 database is opened as it stands (roadmap Q-1). A session token is stored
-- only as the hex of its SHA-256 hash; a user's sessions go with the user.
IF SCHEMA_ID(N'deskizr') IS NULL
    EXEC (N'CREATE SCHEMA deskizr');
GO

IF OBJECT_ID(N'deskizr.UserSessions', N'U') IS NULL
BEGIN
    CREATE TABLE deskizr.UserSessions (
        Id uniqueidentifier NOT NULL,
        UserId nvarchar(128) NOT NULL,
        TokenHash nvarchar(64) NOT NULL,
        SecurityStamp nvarchar(max) NULL,
        Persistent bit NOT NULL,
        Created datetimeoffset NOT NULL,
        LastUsed datetimeoffset NOT NULL,
        Expires datetimeoffset NOT NULL,
        Revoked datetimeoffset NULL,
        CONSTRAINT PK_UserSessions PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_UserSessions_IdentityUsers FOREIGN KEY (UserId) REFERENCES dbo.IdentityUsers (Id) ON DELETE CASCADE);
    CREATE UNIQUE NONCLUSTERED INDEX IX_UserSessions_TokenHash ON deskizr.UserSessions (TokenHash);
    CREATE NONCLUSTERED INDEX IX_UserSessions_UserId ON deskizr.UserSessions (UserId);
END;
