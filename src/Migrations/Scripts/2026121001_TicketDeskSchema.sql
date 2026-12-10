-- Roadmap item P-003 (DEV-5): the TicketDesk 2.5 schema as its last EF6 migrations leave it, in place of the EF6 migrations
-- (TicketDesk.Domain/Migrations/, the domain schema up to Td2.5.022) and the automatic migrations of the identity and push
-- notification contexts (TicketDesk.Web.Identity/Migrations/Configuration.cs, TicketDesk.PushNotifications/Migrations/
-- Configuration.cs). The same tables, columns in the same order, keys, indexes, foreign keys and defaults, under the same names;
-- the EF6 history table __MigrationHistory is not carried over. Each table is created only when it is not there yet, so an
-- existing TicketDesk 2.5 database keeps its tables and its data (roadmap Q-1).

IF OBJECT_ID(N'dbo.Projects', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Projects (
        ProjectId int IDENTITY(1,1) NOT NULL,
        ProjectName nvarchar(100) NOT NULL,
        ProjectDescription nvarchar(500) NULL,
        [Version] rowversion NOT NULL,
        CONSTRAINT [PK_dbo.Projects] PRIMARY KEY CLUSTERED (ProjectId));
END;

IF OBJECT_ID(N'dbo.Tickets', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Tickets (
        TicketId int IDENTITY(1,1) NOT NULL,
        TicketType nvarchar(50) NOT NULL,
        Category nvarchar(50) NOT NULL,
        Title nvarchar(500) NOT NULL,
        Details nvarchar(max) NOT NULL,
        IsHtml bit NOT NULL,
        TagList nvarchar(100) NULL,
        CreatedBy nvarchar(256) NOT NULL,
        CreatedDate datetimeoffset NOT NULL DEFAULT (sysdatetimeoffset()),
        [Owner] nvarchar(256) NOT NULL,
        AssignedTo nvarchar(256) NULL,
        TicketStatus int NOT NULL,
        CurrentStatusDate datetimeoffset NOT NULL,
        CurrentStatusSetBy nvarchar(256) NOT NULL,
        LastUpdateBy nvarchar(256) NOT NULL,
        LastUpdateDate datetimeoffset NOT NULL,
        [Priority] nvarchar(25) NULL,
        AffectsCustomer bit NOT NULL,
        [Version] rowversion NOT NULL,
        ProjectId int NOT NULL DEFAULT ((1)),
        DueDate datetimeoffset NULL,
        EstimatedDuration decimal(18,2) NULL,
        ActualDuration decimal(18,2) NULL,
        TargetDate datetimeoffset NULL,
        ResolutionDate datetimeoffset NULL,
        CONSTRAINT [PK_dbo.Tickets] PRIMARY KEY CLUSTERED (TicketId),
        CONSTRAINT [FK_dbo.Tickets_dbo.Projects_ProjectId] FOREIGN KEY (ProjectId) REFERENCES dbo.Projects (ProjectId));
    CREATE NONCLUSTERED INDEX IX_ProjectId ON dbo.Tickets (ProjectId);
END;

IF OBJECT_ID(N'dbo.TicketEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TicketEvents (
        TicketId int NOT NULL,
        EventId int IDENTITY(1,1) NOT NULL,
        EventDescription nvarchar(500) NULL,
        Comment nvarchar(max) NULL,
        IsHtml bit NOT NULL,
        EventBy nvarchar(256) NOT NULL,
        EventDate datetimeoffset NOT NULL DEFAULT (sysdatetimeoffset()),
        [Version] rowversion NOT NULL,
        ForActivity int NOT NULL DEFAULT ((16384)),
        CONSTRAINT [PK_dbo.TicketEvents] PRIMARY KEY CLUSTERED (TicketId, EventId),
        CONSTRAINT [FK_dbo.TicketComments_dbo.Tickets_TicketId] FOREIGN KEY (TicketId) REFERENCES dbo.Tickets (TicketId) ON DELETE CASCADE);
    CREATE NONCLUSTERED INDEX IX_TicketId ON dbo.TicketEvents (TicketId);
END;

IF OBJECT_ID(N'dbo.TicketSubscribers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TicketSubscribers (
        TicketId int NOT NULL,
        SubscriberId nvarchar(256) NOT NULL DEFAULT (''),
        CONSTRAINT [PK_dbo.TicketSubscribers] PRIMARY KEY CLUSTERED (TicketId, SubscriberId),
        CONSTRAINT [FK_dbo.TicketSubscribers_dbo.Tickets_TicketId] FOREIGN KEY (TicketId) REFERENCES dbo.Tickets (TicketId) ON DELETE CASCADE);
    CREATE NONCLUSTERED INDEX IX_TicketId ON dbo.TicketSubscribers (TicketId);
END;

IF OBJECT_ID(N'dbo.TicketEventNotifications', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TicketEventNotifications (
        TicketId int NOT NULL,
        EventId int NOT NULL,
        SubscriberId nvarchar(256) NOT NULL,
        IsNew bit NOT NULL,
        IsRead bit NOT NULL,
        [Version] rowversion NOT NULL,
        CONSTRAINT [PK_dbo.TicketEventNotifications] PRIMARY KEY CLUSTERED (TicketId, EventId, SubscriberId),
        CONSTRAINT [FK_dbo.TicketEventNotifications_dbo.TicketEvents_TicketId_EventId] FOREIGN KEY (TicketId, EventId)
            REFERENCES dbo.TicketEvents (TicketId, EventId) ON DELETE CASCADE,
        CONSTRAINT [FK_dbo.TicketEventNotifications_dbo.TicketSubscribers_TicketId_SubscriberId] FOREIGN KEY (TicketId, SubscriberId)
            REFERENCES dbo.TicketSubscribers (TicketId, SubscriberId));
    CREATE NONCLUSTERED INDEX IX_EventId ON dbo.TicketEventNotifications (EventId);
    CREATE NONCLUSTERED INDEX IX_SubscriberUserName ON dbo.TicketEventNotifications (SubscriberId);
    CREATE NONCLUSTERED INDEX IX_TicketId_EventId ON dbo.TicketEventNotifications (TicketId, EventId);
    CREATE NONCLUSTERED INDEX IX_TicketId_SubscriberId ON dbo.TicketEventNotifications (TicketId, SubscriberId);
END;

IF OBJECT_ID(N'dbo.TicketTags', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TicketTags (
        TicketTagId int IDENTITY(1,1) NOT NULL,
        TagName nvarchar(100) NOT NULL,
        TicketId int NOT NULL,
        CONSTRAINT [PK_dbo.TicketTags] PRIMARY KEY CLUSTERED (TicketTagId),
        CONSTRAINT [FK_dbo.TicketTags_dbo.Tickets_TicketId] FOREIGN KEY (TicketId) REFERENCES dbo.Tickets (TicketId) ON DELETE CASCADE);
    CREATE NONCLUSTERED INDEX IX_TicketId ON dbo.TicketTags (TicketId);
END;

IF OBJECT_ID(N'dbo.ApplicationSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ApplicationSettings (
        ApplicationName nvarchar(128) NOT NULL,
        PermissionsSettingsJson nvarchar(max) NULL,
        SelectListSettingsJson nvarchar(max) NULL,
        SecuritySettingsJson nvarchar(max) NULL,
        ClientSettingsJson nvarchar(max) NULL,
        CONSTRAINT [PK_dbo.ApplicationSettings] PRIMARY KEY CLUSTERED (ApplicationName));
END;

IF OBJECT_ID(N'dbo.UserSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserSettings (
        UserId nvarchar(256) NOT NULL,
        ListSettingsJson nvarchar(max) NULL,
        SelectedProjectId int NULL,
        CONSTRAINT [PK_dbo.UserSettings] PRIMARY KEY CLUSTERED (UserId));
END;

IF OBJECT_ID(N'dbo.IdentityRoles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IdentityRoles (
        Id nvarchar(128) NOT NULL,
        [Name] nvarchar(256) NOT NULL,
        DisplayName nvarchar(100) NULL,
        [Description] nvarchar(500) NULL,
        Discriminator nvarchar(128) NOT NULL,
        CONSTRAINT [PK_dbo.IdentityRoles] PRIMARY KEY CLUSTERED (Id));
    CREATE UNIQUE NONCLUSTERED INDEX RoleNameIndex ON dbo.IdentityRoles ([Name]);
END;

IF OBJECT_ID(N'dbo.IdentityUsers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IdentityUsers (
        Id nvarchar(128) NOT NULL,
        DisplayName nvarchar(100) NOT NULL,
        Email nvarchar(256) NULL,
        EmailConfirmed bit NOT NULL,
        PasswordHash nvarchar(max) NULL,
        SecurityStamp nvarchar(max) NULL,
        PhoneNumber nvarchar(max) NULL,
        PhoneNumberConfirmed bit NOT NULL,
        TwoFactorEnabled bit NOT NULL,
        LockoutEndDateUtc datetime NULL,
        LockoutEnabled bit NOT NULL,
        AccessFailedCount int NOT NULL,
        UserName nvarchar(256) NOT NULL,
        CONSTRAINT [PK_dbo.IdentityUsers] PRIMARY KEY CLUSTERED (Id));
    CREATE UNIQUE NONCLUSTERED INDEX UserNameIndex ON dbo.IdentityUsers (UserName);
END;

IF OBJECT_ID(N'dbo.IdentityUserRoles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IdentityUserRoles (
        UserId nvarchar(128) NOT NULL,
        RoleId nvarchar(128) NOT NULL,
        CONSTRAINT [PK_dbo.IdentityUserRoles] PRIMARY KEY CLUSTERED (UserId, RoleId),
        CONSTRAINT [FK_dbo.IdentityUserRoles_dbo.IdentityRoles_RoleId] FOREIGN KEY (RoleId) REFERENCES dbo.IdentityRoles (Id) ON DELETE CASCADE,
        CONSTRAINT [FK_dbo.IdentityUserRoles_dbo.IdentityUsers_UserId] FOREIGN KEY (UserId) REFERENCES dbo.IdentityUsers (Id) ON DELETE CASCADE);
    CREATE NONCLUSTERED INDEX IX_RoleId ON dbo.IdentityUserRoles (RoleId);
    CREATE NONCLUSTERED INDEX IX_UserId ON dbo.IdentityUserRoles (UserId);
END;

IF OBJECT_ID(N'dbo.IdentityUserClaims', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IdentityUserClaims (
        Id int IDENTITY(1,1) NOT NULL,
        UserId nvarchar(128) NOT NULL,
        ClaimType nvarchar(max) NULL,
        ClaimValue nvarchar(max) NULL,
        CONSTRAINT [PK_dbo.IdentityUserClaims] PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT [FK_dbo.IdentityUserClaims_dbo.IdentityUsers_UserId] FOREIGN KEY (UserId) REFERENCES dbo.IdentityUsers (Id) ON DELETE CASCADE);
    CREATE NONCLUSTERED INDEX IX_UserId ON dbo.IdentityUserClaims (UserId);
END;

IF OBJECT_ID(N'dbo.IdentityUserLogins', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.IdentityUserLogins (
        LoginProvider nvarchar(128) NOT NULL,
        ProviderKey nvarchar(128) NOT NULL,
        UserId nvarchar(128) NOT NULL,
        CONSTRAINT [PK_dbo.IdentityUserLogins] PRIMARY KEY CLUSTERED (LoginProvider, ProviderKey, UserId),
        CONSTRAINT [FK_dbo.IdentityUserLogins_dbo.IdentityUsers_UserId] FOREIGN KEY (UserId) REFERENCES dbo.IdentityUsers (Id) ON DELETE CASCADE);
    CREATE NONCLUSTERED INDEX IX_UserId ON dbo.IdentityUserLogins (UserId);
END;

IF SCHEMA_ID(N'notifications') IS NULL
    EXEC (N'CREATE SCHEMA notifications');
GO

IF OBJECT_ID(N'notifications.ApplicationPushNotificationSettings', N'U') IS NULL
BEGIN
    CREATE TABLE notifications.ApplicationPushNotificationSettings (
        ApplicationName nvarchar(128) NOT NULL,
        PushNotificationSettingsJson nvarchar(max) NULL,
        CONSTRAINT [PK_notifications.ApplicationPushNotificationSettings] PRIMARY KEY CLUSTERED (ApplicationName));
END;

IF OBJECT_ID(N'notifications.SubscriberPushNotificationSettings', N'U') IS NULL
BEGIN
    CREATE TABLE notifications.SubscriberPushNotificationSettings (
        SubscriberId nvarchar(256) NOT NULL,
        IsEnabled bit NOT NULL,
        CONSTRAINT [PK_notifications.SubscriberPushNotificationSettings] PRIMARY KEY CLUSTERED (SubscriberId));
END;

IF OBJECT_ID(N'notifications.PushNotificationDestinations', N'U') IS NULL
BEGIN
    CREATE TABLE notifications.PushNotificationDestinations (
        DestinationId int IDENTITY(1,1) NOT NULL,
        SubscriberName nvarchar(100) NULL,
        DestinationAddress nvarchar(256) NULL,
        DestinationType nvarchar(50) NULL,
        SubscriberId nvarchar(256) NULL,
        CONSTRAINT [PK_notifications.PushNotificationDestinations] PRIMARY KEY CLUSTERED (DestinationId),
        CONSTRAINT [FK_notifications.PushNotificationDestinations_notifications.SubscriberPushNotificationSettings_SubscriberId]
            FOREIGN KEY (SubscriberId) REFERENCES notifications.SubscriberPushNotificationSettings (SubscriberId));
    CREATE UNIQUE NONCLUSTERED INDEX IX_SubscriberDestination
        ON notifications.PushNotificationDestinations (SubscriberName, DestinationAddress, DestinationType, SubscriberId);
END;

IF OBJECT_ID(N'notifications.PushNotificationItems', N'U') IS NULL
BEGIN
    CREATE TABLE notifications.PushNotificationItems (
        ContentSourceId int NOT NULL,
        PushNotificationItemId int IDENTITY(1,1) NOT NULL,
        ContentSourceType nvarchar(100) NOT NULL,
        SubscriberId nvarchar(256) NOT NULL,
        DestinationId int NOT NULL,
        CreatedDate datetimeoffset NOT NULL,
        ScheduledSendDate datetimeoffset NULL,
        DeliveryStatus int NOT NULL,
        RetryCount int NOT NULL,
        MessageContent nvarchar(max) NULL,
        CONSTRAINT [PK_notifications.PushNotificationItems] PRIMARY KEY CLUSTERED (PushNotificationItemId),
        CONSTRAINT [FK_notifications.PushNotificationItems_notifications.PushNotificationDestinations_DestinationId]
            FOREIGN KEY (DestinationId) REFERENCES notifications.PushNotificationDestinations (DestinationId) ON DELETE CASCADE);
    CREATE NONCLUSTERED INDEX IX_PushNotificationTarget
        ON notifications.PushNotificationItems (ContentSourceId, ContentSourceType, SubscriberId, DestinationId);
END;

IF OBJECT_ID(N'notifications.TicketPushNotificationItems', N'U') IS NULL
BEGIN
    CREATE TABLE notifications.TicketPushNotificationItems (
        PushNotificationItemId int NOT NULL,
        TicketEventsList nvarchar(max) NULL,
        CanceledEventsList nvarchar(max) NULL,
        CONSTRAINT [PK_notifications.TicketPushNotificationItems] PRIMARY KEY CLUSTERED (PushNotificationItemId),
        CONSTRAINT [FK_notifications.TicketPushNotificationItems_notifications.PushNotificationItems_PushNotificationItemId]
            FOREIGN KEY (PushNotificationItemId) REFERENCES notifications.PushNotificationItems (PushNotificationItemId));
    CREATE NONCLUSTERED INDEX IX_PushNotificationItemId ON notifications.TicketPushNotificationItems (PushNotificationItemId);
END;
