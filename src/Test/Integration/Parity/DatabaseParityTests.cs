using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-003: the database schema and the demo data, read with the same SQL on both applications after their Reset and
/// Start (the original on its demo data, roadmap Q-4; the port started with <c>--demo</c>). The schema is the one the last EF6
/// migrations leave (<c>TicketDesk.Domain/Migrations/</c>, <c>TicketDesk.Web.Identity/Migrations/Configuration.cs</c>), apart from
/// the EF6 history table <c>__MigrationHistory</c> and the port's DbUp journal <c>SchemaVersions</c> (DEV-5). The demo data is
/// what <c>TicketDesk.Domain/Migrations/Configuration.cs:31-44</c>, <c>DemoDataManager.cs:24-119</c> and
/// <c>TicketDesk.Web.Identity/Migrations/DemoIdentityDataManager.cs:52-101</c> write on a new database in demo mode.
/// </summary>
[Collection(DatabaseParityGroup.Name)]
public sealed class DatabaseParityTests(DatabaseParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    private const string User = "17f78f38-fa68-445f-90de-38896140db28";
    private const string Admin = "64165817-9cb5-472f-8bfb-6a35ca54be6a";
    private const string Staff = "72bdddfb-805a-4883-94b9-aa494f5f52dc";

    private const string Lorem =
        "Lorem ipsum dolor sit amet, consectetur adipiscing elit fusce vel sapien elit in malesuada semper mi, id sollicitudin urna fermentum ut fusce varius nisl ac ipsum gravida vel pretium tellus.";

    private const string ColumnsSql = """
        SELECT c.TABLE_NAME + '.' + c.COLUMN_NAME + ' ' + c.DATA_TYPE
          + CASE WHEN c.CHARACTER_MAXIMUM_LENGTH IS NULL THEN '' WHEN c.CHARACTER_MAXIMUM_LENGTH = -1 THEN '(max)' ELSE '(' + CAST(c.CHARACTER_MAXIMUM_LENGTH AS varchar(10)) + ')' END
          + CASE WHEN c.DATA_TYPE = 'decimal' THEN '(' + CAST(c.NUMERIC_PRECISION AS varchar(10)) + ',' + CAST(c.NUMERIC_SCALE AS varchar(10)) + ')' ELSE '' END
          + CASE c.IS_NULLABLE WHEN 'YES' THEN ' null' ELSE ' not null' END
          + CASE WHEN COLUMNPROPERTY(OBJECT_ID(c.TABLE_SCHEMA + '.' + c.TABLE_NAME), c.COLUMN_NAME, 'IsIdentity') = 1 THEN ' identity' ELSE '' END
          + COALESCE(' default ' + c.COLUMN_DEFAULT, '')
        FROM INFORMATION_SCHEMA.COLUMNS c
        WHERE c.TABLE_SCHEMA = 'dbo' AND c.TABLE_NAME NOT IN ('__MigrationHistory', 'SchemaVersions')
        ORDER BY c.TABLE_NAME, c.ORDINAL_POSITION
        """;

    private const string IndexesSql = """
        SELECT OBJECT_NAME(i.object_id) + ' ' + i.name + ' ' + i.type_desc COLLATE DATABASE_DEFAULT
          + CASE WHEN i.is_primary_key = 1 THEN ' primary key' WHEN i.is_unique = 1 THEN ' unique' ELSE '' END
          + ' (' + STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY ic.key_ordinal) + ')'
        FROM sys.indexes i
        JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
        JOIN sys.columns c ON c.object_id = i.object_id AND c.column_id = ic.column_id
        WHERE OBJECT_SCHEMA_NAME(i.object_id) = 'dbo' AND OBJECT_NAME(i.object_id) NOT IN ('__MigrationHistory', 'SchemaVersions')
          AND OBJECTPROPERTY(i.object_id, 'IsUserTable') = 1
        GROUP BY i.object_id, i.name, i.type_desc, i.is_unique, i.is_primary_key
        ORDER BY OBJECT_NAME(i.object_id), i.name
        """;

    private const string ForeignKeysSql = """
        SELECT fk.name + ' ' + OBJECT_NAME(fk.parent_object_id) + '(' + STRING_AGG(pc.name, ',') WITHIN GROUP (ORDER BY k.constraint_column_id) + ') -> '
          + OBJECT_NAME(fk.referenced_object_id) + '(' + STRING_AGG(rc.name, ',') WITHIN GROUP (ORDER BY k.constraint_column_id) + ') on delete ' + fk.delete_referential_action_desc COLLATE DATABASE_DEFAULT
        FROM sys.foreign_keys fk
        JOIN sys.foreign_key_columns k ON k.constraint_object_id = fk.object_id
        JOIN sys.columns pc ON pc.object_id = k.parent_object_id AND pc.column_id = k.parent_column_id
        JOIN sys.columns rc ON rc.object_id = k.referenced_object_id AND rc.column_id = k.referenced_column_id
        WHERE OBJECT_SCHEMA_NAME(fk.parent_object_id) = 'dbo'
        GROUP BY fk.name, fk.parent_object_id, fk.referenced_object_id, fk.delete_referential_action_desc
        ORDER BY fk.name
        """;

    [Fact]
    [Trait("Item", "P-003")]
    public async Task The_tables_and_columns_are_those_the_last_migrations_leave()
    {
        var columns = await LinesAsync(ColumnsSql);

        columns.ShouldBe(
        [
            "ApplicationSettings.ApplicationName nvarchar(128) not null",
            "ApplicationSettings.PermissionsSettingsJson nvarchar(max) null",
            "ApplicationSettings.SelectListSettingsJson nvarchar(max) null",
            "ApplicationSettings.SecuritySettingsJson nvarchar(max) null",
            "ApplicationSettings.ClientSettingsJson nvarchar(max) null",
            "IdentityRoles.Id nvarchar(128) not null",
            "IdentityRoles.Name nvarchar(256) not null",
            "IdentityRoles.DisplayName nvarchar(100) null",
            "IdentityRoles.Description nvarchar(500) null",
            "IdentityRoles.Discriminator nvarchar(128) not null",
            "IdentityUserClaims.Id int not null identity",
            "IdentityUserClaims.UserId nvarchar(128) not null",
            "IdentityUserClaims.ClaimType nvarchar(max) null",
            "IdentityUserClaims.ClaimValue nvarchar(max) null",
            "IdentityUserLogins.LoginProvider nvarchar(128) not null",
            "IdentityUserLogins.ProviderKey nvarchar(128) not null",
            "IdentityUserLogins.UserId nvarchar(128) not null",
            "IdentityUserRoles.UserId nvarchar(128) not null",
            "IdentityUserRoles.RoleId nvarchar(128) not null",
            "IdentityUsers.Id nvarchar(128) not null",
            "IdentityUsers.DisplayName nvarchar(100) not null",
            "IdentityUsers.Email nvarchar(256) null",
            "IdentityUsers.EmailConfirmed bit not null",
            "IdentityUsers.PasswordHash nvarchar(max) null",
            "IdentityUsers.SecurityStamp nvarchar(max) null",
            "IdentityUsers.PhoneNumber nvarchar(max) null",
            "IdentityUsers.PhoneNumberConfirmed bit not null",
            "IdentityUsers.TwoFactorEnabled bit not null",
            "IdentityUsers.LockoutEndDateUtc datetime null",
            "IdentityUsers.LockoutEnabled bit not null",
            "IdentityUsers.AccessFailedCount int not null",
            "IdentityUsers.UserName nvarchar(256) not null",
            "Projects.ProjectId int not null identity",
            "Projects.ProjectName nvarchar(100) not null",
            "Projects.ProjectDescription nvarchar(500) null",
            "Projects.Version timestamp not null",
            "TicketEventNotifications.TicketId int not null",
            "TicketEventNotifications.EventId int not null",
            "TicketEventNotifications.SubscriberId nvarchar(256) not null",
            "TicketEventNotifications.IsNew bit not null",
            "TicketEventNotifications.IsRead bit not null",
            "TicketEventNotifications.Version timestamp not null",
            "TicketEvents.TicketId int not null",
            "TicketEvents.EventId int not null identity",
            "TicketEvents.EventDescription nvarchar(500) null",
            "TicketEvents.Comment nvarchar(max) null",
            "TicketEvents.IsHtml bit not null",
            "TicketEvents.EventBy nvarchar(256) not null",
            "TicketEvents.EventDate datetimeoffset not null default (sysdatetimeoffset())",
            "TicketEvents.Version timestamp not null",
            "TicketEvents.ForActivity int not null default ((16384))",
            "Tickets.TicketId int not null identity",
            "Tickets.TicketType nvarchar(50) not null",
            "Tickets.Category nvarchar(50) not null",
            "Tickets.Title nvarchar(500) not null",
            "Tickets.Details nvarchar(max) not null",
            "Tickets.IsHtml bit not null",
            "Tickets.TagList nvarchar(100) null",
            "Tickets.CreatedBy nvarchar(256) not null",
            "Tickets.CreatedDate datetimeoffset not null default (sysdatetimeoffset())",
            "Tickets.Owner nvarchar(256) not null",
            "Tickets.AssignedTo nvarchar(256) null",
            "Tickets.TicketStatus int not null",
            "Tickets.CurrentStatusDate datetimeoffset not null",
            "Tickets.CurrentStatusSetBy nvarchar(256) not null",
            "Tickets.LastUpdateBy nvarchar(256) not null",
            "Tickets.LastUpdateDate datetimeoffset not null",
            "Tickets.Priority nvarchar(25) null",
            "Tickets.AffectsCustomer bit not null",
            "Tickets.Version timestamp not null",
            "Tickets.ProjectId int not null default ((1))",
            "Tickets.DueDate datetimeoffset null",
            "Tickets.EstimatedDuration decimal(18,2) null",
            "Tickets.ActualDuration decimal(18,2) null",
            "Tickets.TargetDate datetimeoffset null",
            "Tickets.ResolutionDate datetimeoffset null",
            "TicketSubscribers.TicketId int not null",
            "TicketSubscribers.SubscriberId nvarchar(256) not null default ('')",
            "TicketTags.TicketTagId int not null identity",
            "TicketTags.TagName nvarchar(100) not null",
            "TicketTags.TicketId int not null",
            "UserSettings.UserId nvarchar(256) not null",
            "UserSettings.ListSettingsJson nvarchar(max) null",
            "UserSettings.SelectedProjectId int null",
        ]);
    }

    [Fact]
    [Trait("Item", "P-003")]
    public async Task The_keys_indexes_and_foreign_keys_are_those_the_last_migrations_leave()
    {
        var indexes = await LinesAsync(IndexesSql);
        var foreignKeys = await LinesAsync(ForeignKeysSql);

        indexes.ShouldBe(
        [
            "ApplicationSettings PK_dbo.ApplicationSettings CLUSTERED primary key (ApplicationName)",
            "IdentityRoles PK_dbo.IdentityRoles CLUSTERED primary key (Id)",
            "IdentityRoles RoleNameIndex NONCLUSTERED unique (Name)",
            "IdentityUserClaims IX_UserId NONCLUSTERED (UserId)",
            "IdentityUserClaims PK_dbo.IdentityUserClaims CLUSTERED primary key (Id)",
            "IdentityUserLogins IX_UserId NONCLUSTERED (UserId)",
            "IdentityUserLogins PK_dbo.IdentityUserLogins CLUSTERED primary key (LoginProvider,ProviderKey,UserId)",
            "IdentityUserRoles IX_RoleId NONCLUSTERED (RoleId)",
            "IdentityUserRoles IX_UserId NONCLUSTERED (UserId)",
            "IdentityUserRoles PK_dbo.IdentityUserRoles CLUSTERED primary key (UserId,RoleId)",
            "IdentityUsers PK_dbo.IdentityUsers CLUSTERED primary key (Id)",
            "IdentityUsers UserNameIndex NONCLUSTERED unique (UserName)",
            "Projects PK_dbo.Projects CLUSTERED primary key (ProjectId)",
            "TicketEventNotifications IX_EventId NONCLUSTERED (EventId)",
            "TicketEventNotifications IX_SubscriberUserName NONCLUSTERED (SubscriberId)",
            "TicketEventNotifications IX_TicketId_EventId NONCLUSTERED (TicketId,EventId)",
            "TicketEventNotifications IX_TicketId_SubscriberId NONCLUSTERED (TicketId,SubscriberId)",
            "TicketEventNotifications PK_dbo.TicketEventNotifications CLUSTERED primary key (TicketId,EventId,SubscriberId)",
            "TicketEvents IX_TicketId NONCLUSTERED (TicketId)",
            "TicketEvents PK_dbo.TicketEvents CLUSTERED primary key (TicketId,EventId)",
            "Tickets IX_ProjectId NONCLUSTERED (ProjectId)",
            "Tickets PK_dbo.Tickets CLUSTERED primary key (TicketId)",
            "TicketSubscribers IX_TicketId NONCLUSTERED (TicketId)",
            "TicketSubscribers PK_dbo.TicketSubscribers CLUSTERED primary key (TicketId,SubscriberId)",
            "TicketTags IX_TicketId NONCLUSTERED (TicketId)",
            "TicketTags PK_dbo.TicketTags CLUSTERED primary key (TicketTagId)",
            "UserSettings PK_dbo.UserSettings CLUSTERED primary key (UserId)",
        ]);
        foreignKeys.ShouldBe(
        [
            "FK_dbo.IdentityUserClaims_dbo.IdentityUsers_UserId IdentityUserClaims(UserId) -> IdentityUsers(Id) on delete CASCADE",
            "FK_dbo.IdentityUserLogins_dbo.IdentityUsers_UserId IdentityUserLogins(UserId) -> IdentityUsers(Id) on delete CASCADE",
            "FK_dbo.IdentityUserRoles_dbo.IdentityRoles_RoleId IdentityUserRoles(RoleId) -> IdentityRoles(Id) on delete CASCADE",
            "FK_dbo.IdentityUserRoles_dbo.IdentityUsers_UserId IdentityUserRoles(UserId) -> IdentityUsers(Id) on delete CASCADE",
            "FK_dbo.TicketComments_dbo.Tickets_TicketId TicketEvents(TicketId) -> Tickets(TicketId) on delete CASCADE",
            "FK_dbo.TicketEventNotifications_dbo.TicketEvents_TicketId_EventId TicketEventNotifications(TicketId,EventId) -> TicketEvents(TicketId,EventId) on delete CASCADE",
            "FK_dbo.TicketEventNotifications_dbo.TicketSubscribers_TicketId_SubscriberId TicketEventNotifications(TicketId,SubscriberId) -> TicketSubscribers(TicketId,SubscriberId) on delete NO_ACTION",
            "FK_dbo.Tickets_dbo.Projects_ProjectId Tickets(ProjectId) -> Projects(ProjectId) on delete NO_ACTION",
            "FK_dbo.TicketSubscribers_dbo.Tickets_TicketId TicketSubscribers(TicketId) -> Tickets(TicketId) on delete CASCADE",
            "FK_dbo.TicketTags_dbo.Tickets_TicketId TicketTags(TicketId) -> Tickets(TicketId) on delete CASCADE",
        ]);
    }

    [Fact]
    [Trait("Item", "P-003")]
    public async Task A_new_database_gets_the_Default_project_and_the_demo_project()
    {
        var projects = await LinesAsync("SELECT CAST(ProjectId AS varchar(10)) + '|' + ProjectName + '|' + ProjectDescription FROM Projects ORDER BY ProjectId");

        projects.ShouldBe(["1|Default|Default project", "2|NullSoft|NullSoft Rocks"]);
    }

    [Fact]
    [Trait("Item", "P-003")]
    public async Task The_demo_data_holds_37_tickets_and_no_subscriber_notification_or_user_setting()
    {
        var counts = await LinesAsync("""
            SELECT 'Tickets ' + CAST(COUNT(*) AS varchar(10)) FROM Tickets
            UNION ALL SELECT 'TicketEvents ' + CAST(COUNT(*) AS varchar(10)) FROM TicketEvents
            UNION ALL SELECT 'TicketTags ' + CAST(COUNT(*) AS varchar(10)) FROM TicketTags
            UNION ALL SELECT 'TicketSubscribers ' + CAST(COUNT(*) AS varchar(10)) FROM TicketSubscribers
            UNION ALL SELECT 'TicketEventNotifications ' + CAST(COUNT(*) AS varchar(10)) FROM TicketEventNotifications
            UNION ALL SELECT 'UserSettings ' + CAST(COUNT(*) AS varchar(10)) FROM UserSettings
            """);

        counts.ShouldBe(["Tickets 37", "TicketEvents 37", "TicketTags 74", "TicketSubscribers 0", "TicketEventNotifications 0", "UserSettings 0"]);
    }

    /// <summary>
    /// One demo ticket (<c>DemoDataManager.cs:43-117</c>): the unassigned ticket first, then one per title, each a day older than the
    /// one before, the even ones questions about hardware by the admin, the odd ones software problems by the regular user,
    /// "Test Ticket L" closed; its one event, "created the ticket" by its creator; its two tags.
    /// </summary>
    [Theory]
    [Trait("Item", "P-003")]
    [InlineData(1, "Test Unassigned Ticket", "Problem", "Hardware", User, null, 0, 0, 0)]
    [InlineData(2, "Test Ticket A", "Problem", "Software", User, Admin, 0, 1, 2)]
    [InlineData(3, "Test Ticket B", "Question", "Hardware", Admin, Admin, 0, 2, 2)]
    [InlineData(4, "Test Ticket C", "Problem", "Software", User, Admin, 0, 3, 2)]
    [InlineData(5, "Test Ticket D", "Question", "Hardware", Admin, Admin, 0, 4, 2)]
    [InlineData(6, "Test Ticket E", "Problem", "Software", User, Admin, 0, 5, 2)]
    [InlineData(7, "Test Ticket F", "Question", "Hardware", Admin, Admin, 0, 6, 2)]
    [InlineData(8, "Test Ticket G", "Problem", "Software", User, Admin, 0, 7, 2)]
    [InlineData(9, "Test Ticket H", "Question", "Hardware", Admin, Admin, 0, 8, 2)]
    [InlineData(10, "Test Ticket I", "Problem", "Software", User, Admin, 0, 9, 2)]
    [InlineData(11, "Test Ticket J", "Question", "Hardware", Admin, Admin, 0, 10, 2)]
    [InlineData(12, "Test Ticket K", "Problem", "Software", User, Admin, 0, 11, 2)]
    [InlineData(13, "Test Ticket L", "Question", "Hardware", Admin, Admin, 3, 12, 2)]
    [InlineData(14, "Test Ticket M", "Problem", "Software", User, Admin, 0, 13, 2)]
    [InlineData(15, "Test Ticket N", "Question", "Hardware", Admin, Admin, 0, 14, 2)]
    [InlineData(16, "Test Ticket O", "Problem", "Software", User, Admin, 0, 15, 2)]
    [InlineData(17, "Test Ticket P", "Question", "Hardware", Admin, Admin, 0, 16, 2)]
    [InlineData(18, "Test Ticket Q", "Problem", "Software", User, Admin, 0, 17, 2)]
    [InlineData(19, "Test Ticket R", "Question", "Hardware", Admin, Admin, 0, 18, 2)]
    [InlineData(20, "Test Ticket A1", "Problem", "Software", User, Admin, 0, 19, 2)]
    [InlineData(21, "Test Ticket B1", "Question", "Hardware", Admin, Admin, 0, 20, 2)]
    [InlineData(22, "Test Ticket C1", "Problem", "Software", User, Admin, 0, 21, 2)]
    [InlineData(23, "Test Ticket D1", "Question", "Hardware", Admin, Admin, 0, 22, 2)]
    [InlineData(24, "Test Ticket E1", "Problem", "Software", User, Admin, 0, 23, 2)]
    [InlineData(25, "Test Ticket F1", "Question", "Hardware", Admin, Admin, 0, 24, 2)]
    [InlineData(26, "Test Ticket G1", "Problem", "Software", User, Admin, 0, 25, 2)]
    [InlineData(27, "Test Ticket H1", "Question", "Hardware", Admin, Admin, 0, 26, 2)]
    [InlineData(28, "Test Ticket I1", "Problem", "Software", User, Admin, 0, 27, 2)]
    [InlineData(29, "Test Ticket J1", "Question", "Hardware", Admin, Admin, 0, 28, 2)]
    [InlineData(30, "Test Ticket K1", "Problem", "Software", User, Admin, 0, 29, 2)]
    [InlineData(31, "Test Ticket L1", "Question", "Hardware", Admin, Admin, 0, 30, 2)]
    [InlineData(32, "Test Ticket M1", "Problem", "Software", User, Admin, 0, 31, 2)]
    [InlineData(33, "Test Ticket N1", "Question", "Hardware", Admin, Admin, 0, 32, 2)]
    [InlineData(34, "Test Ticket O1", "Problem", "Software", User, Admin, 0, 33, 2)]
    [InlineData(35, "Test Ticket P1", "Question", "Hardware", Admin, Admin, 0, 34, 2)]
    [InlineData(36, "Test Ticket Q1", "Problem", "Software", User, Admin, 0, 35, 2)]
    [InlineData(37, "Test Ticket R1", "Question", "Hardware", Admin, Admin, 0, 36, 2)]
    public async Task A_demo_ticket_is_seeded_as_the_original_seeds_it(
        int id, string title, string type, string category, string createdBy, string? assignedTo, int status, int daysOlder, int hoursToLastUpdate)
    {
        var ticket = await RowAsync(
            """
            SELECT ProjectId, TicketType, Category, Title, Details, IsHtml, TagList, CreatedBy, CreatedDate, Owner, AssignedTo, TicketStatus,
                   CurrentStatusDate, CurrentStatusSetBy, LastUpdateBy, LastUpdateDate, Priority, AffectsCustomer,
                   DueDate, EstimatedDuration, ActualDuration, TargetDate, ResolutionDate
            FROM Tickets WHERE TicketId = @id
            """,
            id);
        var first = await RowAsync("SELECT CurrentStatusDate FROM Tickets WHERE TicketId = @id", 1);
        var events = await RowsAsync("SELECT EventId, EventDescription, Comment, IsHtml, EventBy, EventDate, ForActivity FROM TicketEvents WHERE TicketId = @id", id);
        var tags = await LinesAsync("SELECT CAST(TicketTagId AS varchar(10)) + '|' + TagName FROM TicketTags WHERE TicketId = @id ORDER BY TicketTagId", id);
        var seeded = (DateTimeOffset)first["CurrentStatusDate"]!;
        var statusDate = (DateTimeOffset)ticket["CurrentStatusDate"]!;

        ticket["ProjectId"].ShouldBe(1);
        ticket["TicketType"].ShouldBe(type);
        ticket["Category"].ShouldBe(category);
        ticket["Title"].ShouldBe(title);
        ticket["Details"].ShouldBe(Lorem);
        ticket["IsHtml"].ShouldBe(false);
        ticket["TagList"].ShouldBe("test,moretest");
        ticket["CreatedBy"].ShouldBe(createdBy);
        ticket["Owner"].ShouldBe(createdBy);
        ticket["AssignedTo"].ShouldBe(assignedTo);
        ticket["TicketStatus"].ShouldBe(status);
        ticket["CurrentStatusSetBy"].ShouldBe(Staff);
        ticket["LastUpdateBy"].ShouldBe(Staff);
        ticket["Priority"].ShouldBe("Low");
        ticket["AffectsCustomer"].ShouldBe(false);
        new[] { ticket["DueDate"], ticket["EstimatedDuration"], ticket["ActualDuration"], ticket["TargetDate"], ticket["ResolutionDate"] }
            .ShouldAllBe(value => value == null);
        (seeded.AddDays(-daysOlder) - statusDate).Duration().ShouldBeLessThan(TimeSpan.FromMinutes(1));
        statusDate.Offset.ShouldBe(TimeZoneInfo.Local.GetUtcOffset(statusDate));
        (((DateTimeOffset)ticket["LastUpdateDate"]!) - statusDate.AddHours(hoursToLastUpdate)).Duration().ShouldBeLessThan(TimeSpan.FromSeconds(1));
        (((DateTimeOffset)ticket["CreatedDate"]!) - seeded).Duration().ShouldBeLessThan(TimeSpan.FromMinutes(1));
        events.Count.ShouldBe(1);
        events[0]["EventId"].ShouldBe(id);
        events[0]["EventDescription"].ShouldBe("created the ticket");
        events[0]["Comment"].ShouldBeNull();
        events[0]["IsHtml"].ShouldBe(false);
        events[0]["EventBy"].ShouldBe(createdBy);
        events[0]["ForActivity"].ShouldBe(32768);
        (((DateTimeOffset)events[0]["EventDate"]!) - seeded).Duration().ShouldBeLessThan(TimeSpan.FromMinutes(1));
        tags.ShouldBe([$"{(2 * id) - 1}|test", $"{2 * id}|moretest"]);
    }

    [Fact]
    [Trait("Item", "P-003")]
    public async Task The_application_settings_are_the_defaults()
    {
        var settings = await RowsAsync("SELECT ApplicationName, PermissionsSettingsJson, SelectListSettingsJson, SecuritySettingsJson, ClientSettingsJson FROM ApplicationSettings");

        settings.Count.ShouldBe(1);
        settings[0]["ApplicationName"].ShouldBe("TicketDesk");
        settings[0]["PermissionsSettingsJson"].ShouldBe(
            """{"AllowInternalUsersToEditPriority":false,"AllowInternalUsersToEditTags":true,"AllowInternalUsersToSetAssigned":false,"AllowInternalUsersToSetOwner":false}""");
        settings[0]["SelectListSettingsJson"].ShouldBe(
            """{"CategoryList":["Software","Hardware","Network"],"PriorityList":["High","Medium","Low"],"TicketTypesList":["Problem","Question","Request"]}""");
        settings[0]["SecuritySettingsJson"].ShouldBe("""{"DefaultNewUserRoles":["TdPendingUsers"],"DefaultLogonDomain":null}""");
        settings[0]["ClientSettingsJson"].ShouldBe("""{"Settings":{}}""");
    }

    [Fact]
    [Trait("Item", "P-003")]
    public async Task The_four_roles_exist_with_their_names_and_descriptions()
    {
        var roles = await LinesAsync("SELECT Name + '|' + DisplayName + '|' + Description + '|' + Discriminator FROM IdentityRoles ORDER BY Name");

        roles.ShouldBe(
        [
            "TdAdministrators|Administrator|Can manage settings, users, and access application logs|TicketDeskRole",
            "TdHelpDeskUsers|Help Desk Staff|May be assigned tickets, have full control over all existing tickets.|TicketDeskRole",
            "TdInternalUsers|Internal User|Can submit tickets and view all existing tickets.|TicketDeskRole",
            "TdPendingUsers|Pending Approval|Users that have registered, but who's accounts have not been approved by an Administrator.|TicketDeskRole",
        ]);
    }

    [Fact]
    [Trait("Item", "P-003")]
    public async Task The_three_demo_users_exist_in_their_roles()
    {
        var users = await LinesAsync("""
            SELECT u.Id + '|' + u.UserName + '|' + u.Email + '|' + u.DisplayName + '|' + r.Name
              + '|' + CAST(u.EmailConfirmed AS char(1)) + CAST(u.PhoneNumberConfirmed AS char(1)) + CAST(u.TwoFactorEnabled AS char(1))
              + CAST(u.LockoutEnabled AS char(1)) + '|' + CAST(u.AccessFailedCount AS varchar(10))
              + '|' + COALESCE(u.PhoneNumber, 'no phone') + '|' + COALESCE(CONVERT(varchar(30), u.LockoutEndDateUtc, 126), 'no lockout')
            FROM IdentityUsers u JOIN IdentityUserRoles ur ON ur.UserId = u.Id JOIN IdentityRoles r ON r.Id = ur.RoleId
            ORDER BY u.UserName, r.Name
            """);

        users.ShouldBe(
        [
            $"{Admin}|admin@example.com|admin@example.com|Admin User|TdAdministrators|0001|0|no phone|no lockout",
            $"{Staff}|staff@example.com|staff@example.com|HelpDesk User|TdHelpDeskUsers|0001|0|no phone|no lockout",
            $"{User}|user@example.com|user@example.com|Regular User|TdInternalUsers|0001|0|no phone|no lockout",
        ]);
    }

    [Theory]
    [Trait("Item", "P-003")]
    [InlineData(Admin)]
    [InlineData(Staff)]
    [InlineData(User)]
    public async Task A_demo_user_has_the_demo_password_and_a_security_stamp(string id)
    {
        var user = await RowAsync("SELECT PasswordHash, SecurityStamp FROM IdentityUsers WHERE Id = @id", id);

        new PasswordHasher<object>().VerifyHashedPassword(new object(), (string)user["PasswordHash"]!, "123456")
            .ShouldNotBe(PasswordVerificationResult.Failed);
        Guid.TryParse((string)user["SecurityStamp"]!, out _).ShouldBeTrue();
    }

    private async Task<List<string>> LinesAsync(string sql, object? id = null)
    {
        var rows = await RowsAsync(sql, id);
        return [.. rows.Select(row => (string)row.Values.Single()!)];
    }

    private async Task<Dictionary<string, object?>> RowAsync(string sql, object id) => (await RowsAsync(sql, id)).ShouldHaveSingleItem();

    private async Task<List<Dictionary<string, object?>>> RowsAsync(string sql, object? id = null)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        if (id is not null)
        {
            command.Parameters.AddWithValue("@id", id);
        }

        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<Dictionary<string, object?>>();
        while (await reader.ReadAsync())
        {
            rows.Add(Enumerable.Range(0, reader.FieldCount).ToDictionary(reader.GetName, i => reader.IsDBNull(i) ? null : reader.GetValue(i)));
        }

        return rows;
    }
}
