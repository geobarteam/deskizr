using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Application.Shared.Infrastructure;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Tickets.Infrastructure;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-024 on the API, through its real entry point and container, from the first state of the first-run setup: no database
/// (the test's database dropped before the host starts). The in-process twin of <c>FirstRunSetupParityTests</c> for the database's state and
/// create-database (<c>Controllers/FirstRunSetupController.cs:168-240</c>, <c>Models/SystemInfoViewModel.cs</c>).
/// </summary>
public sealed class TicketDeskFirstRunSetupEmptyApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskFirstRunSetupEmptyApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskFirstRunSetupEmptyApiTests>>, IAsyncLifetime
{
    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public async Task InitializeAsync()
    {
        await api.DropDatabaseAsync();
        _host = api.WithWebHostBuilder(_ => { });
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    [Fact]
    [Trait("Item", "P-024")]
    public async Task An_empty_database_is_not_ready_and_its_state_names_the_server_and_the_catalog()
    {
        using var client = Host.CreateClient();

        using var response = await client.GetAsync("/api/first-run-setup");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var state = await response.Content.ReadFromJsonAsync<DatabaseStateDto>();
        var connection = new SqlConnectionStringBuilder(api.ConnectionString);
        state.ShouldBe(new DatabaseStateDto(
            SetupEnabled: true,
            DatabaseExists: false,
            IsDatabaseReady: false,
            DbEdition: await EditionAsync(),
            IsLocalDb: true,
            ServerName: connection.DataSource.Split('\\')[0],
            SqlInstance: connection.DataSource.Split('\\').Skip(1).FirstOrDefault(),
            IsFileDatabase: false,
            DatabaseName: connection.InitialCatalog,
            AzureWebSiteName: null,
            AzureSqlService: null));
        state!.NeedsSetup.ShouldBeTrue();
    }

    [Fact]
    [Trait("Item", "P-024")]
    public async Task Create_database_makes_the_schema_the_administrator_and_their_settings()
    {
        using var client = Host.CreateClient();

        using var created = await client.PostAsJsonAsync(
            "/api/first-run-setup/create-database", new CreateDatabase { Email = "owner@example.com", Password = "Setup-Pass1", DisplayName = "Site Owner" });

        created.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var state = await client.GetFromJsonAsync<DatabaseStateDto>("/api/first-run-setup");
        (state!.DatabaseExists, state.IsDatabaseReady, state.NeedsSetup).ShouldBe((true, true, false));
        (await LinesAsync("""
            SELECT u.UserName + '|' + u.Email + '|' + u.DisplayName + '|' + r.Name + '|' + CAST(u.EmailConfirmed AS char(1)) + CAST(u.LockoutEnabled AS char(1))
            FROM dbo.IdentityUsers u JOIN dbo.IdentityUserRoles ur ON ur.UserId = u.Id JOIN dbo.IdentityRoles r ON r.Id = ur.RoleId
            """)).ShouldBe(["owner@example.com|owner@example.com|Site Owner|TdAdministrators|01"]);
        (await LinesAsync("SELECT Name FROM dbo.IdentityRoles ORDER BY Name")).ShouldBe(["TdAdministrators", "TdHelpDeskUsers", "TdInternalUsers", "TdPendingUsers"]);
        (await LinesAsync("""
            SELECT CAST(s.IsEnabled AS char(1)) + '|' + d.SubscriberName + '|' + d.DestinationAddress + '|' + d.DestinationType
            FROM notifications.SubscriberPushNotificationSettings s
            JOIN notifications.PushNotificationDestinations d ON d.SubscriberId = s.SubscriberId
            JOIN dbo.IdentityUsers u ON u.Id = s.SubscriberId
            """)).ShouldBe(["1|Site Owner|owner@example.com|email"]);
        (await LinesAsync("SELECT ApplicationName FROM notifications.ApplicationPushNotificationSettings")).ShouldBe(["TicketDesk"]);
        (await LinesAsync("SELECT CAST(ProjectId AS varchar(10)) + '|' + ProjectName FROM dbo.Projects")).ShouldBe(["1|Default"]);

        using var signedIn = await SignedInClientAsync(Host, "owner@example.com", "Setup-Pass1");
        using var search = await signedIn.GetAsync("/api/search?term=anything");
        search.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    /// <summary>
    /// A password the original's password rules refuse (<c>TicketDeskUserManager.cs:59-66</c>, at least 5 characters) is refused with the
    /// rule's message before anything is made, where the original fails with a server error and leaves a database without an administrator
    /// (DEV-41).
    /// </summary>
    [Fact]
    [Trait("Item", "P-024")]
    [Trait("Deviation", "DEV-41")]
    public async Task A_password_the_rules_refuse_is_refused_before_anything_is_made()
    {
        using var client = Host.CreateClient();

        using var refused = await client.PostAsJsonAsync(
            "/api/first-run-setup/create-database", new CreateDatabase { Email = "owner@example.com", Password = "abcd", DisplayName = "Site Owner" });

        refused.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await refused.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors["Password"].ShouldBe(["Passwords must be at least 5 characters."]);
        var state = await client.GetFromJsonAsync<DatabaseStateDto>("/api/first-run-setup");
        (state!.DatabaseExists, state.IsDatabaseReady, state.NeedsSetup).ShouldBe((false, false, true));
    }

    /// <summary>The notification queue and delivery read their settings again after the schema, as the original's <c>Startup.ConfigurePushNotifications()</c> starts them.</summary>
    [Fact]
    [Trait("Item", "P-024")]
    public async Task Create_database_has_the_notification_work_read_its_settings_again()
    {
        using var client = Host.CreateClient();
        var changed = Host.Services.GetRequiredService<NotificationSettingsSignal>().Changed;

        using var created = await client.PostAsJsonAsync(
            "/api/first-run-setup/create-database", new CreateDatabase { Email = "owner@example.com", Password = "Setup-Pass1", DisplayName = "Site Owner" });

        created.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        changed.IsCancellationRequested.ShouldBeTrue();
    }

    /// <summary>
    /// In demo mode the seed after the schema seeds the demo data (the original's migrations' seed and identity initializer), so a demo user
    /// name given to the setup is that user: their password reset, their display name set, TdAdministrators added beside their role
    /// (<c>FirstRunSetupController.cs:203-216</c>); and the search index holds the demo tickets at once.
    /// </summary>
    [Fact]
    [Trait("Item", "P-024")]
    public async Task In_demo_mode_an_existing_user_name_becomes_administrator_and_the_demo_tickets_are_searched()
    {
        await using var demo = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true"));
        using var client = demo.CreateClient();

        using var created = await client.PostAsJsonAsync(
            "/api/first-run-setup/create-database", new CreateDatabase { Email = "user@example.com", Password = "Setup-Pass1", DisplayName = "Site Owner" });

        created.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await LinesAsync("""
            SELECT u.UserName + '|' + u.DisplayName + '|' + STRING_AGG(r.Name, ',') WITHIN GROUP (ORDER BY r.Name)
            FROM dbo.IdentityUsers u JOIN dbo.IdentityUserRoles ur ON ur.UserId = u.Id JOIN dbo.IdentityRoles r ON r.Id = ur.RoleId
            WHERE u.UserName = 'user@example.com' GROUP BY u.UserName, u.DisplayName
            """)).ShouldBe(["user@example.com|Site Owner|TdAdministrators,TdInternalUsers"]);
        using var signedIn = await SignedInClientAsync(demo, "user@example.com", "Setup-Pass1");
        using var anonymous = demo.CreateClient();
        using var oldPassword = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = "user@example.com", Password = "123456" });
        oldPassword.StatusCode.ShouldNotBe(HttpStatusCode.OK);
        var found = await signedIn.GetFromJsonAsync<SearchResultsDto>("/api/search?term=K1");
        found!.Tickets.Select(ticket => ticket.Title).ShouldBe(["Test Ticket K1"]);
    }

    /// <summary>The demo data's reset at start (<c>TicketDesk:ResetDemoDataOnStartup</c>, the original's <c>ticketdesk:ResetDemoDataOnStartup</c>) reaches the setting the seed after create-database reads.</summary>
    [Fact]
    [Trait("Item", "P-024")]
    public async Task The_demo_reset_at_start_is_read_from_its_setting()
    {
        await using var reset = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:ResetDemoDataOnStartup", "true"));
        _ = reset.Server;

        reset.Services.GetRequiredService<SetupSetting>().ResetDemoData.ShouldBeTrue();
    }

    /// <summary>
    /// A database name that holds a closing bracket and a quote is escaped in the statements create-database sends to the server, so the
    /// database of that name is made and brought to the schema (<c>DatabaseConfig.cs:85-187</c> creates whatever catalog the connection names).
    /// </summary>
    [Fact]
    [Trait("Item", "P-024")]
    public async Task A_database_name_with_a_bracket_and_a_quote_is_created()
    {
        var name = new SqlConnectionStringBuilder(api.ConnectionString).InitialCatalog + "_Odd]Name'";
        var connectionString = new SqlConnectionStringBuilder(api.ConnectionString) { InitialCatalog = name }.ConnectionString;
        await using var store = new DataStore(new DbContextOptionsBuilder<DataStore>().UseSqlServer(connectionString).Options);
        var gateway = new DatabaseSetupGateway(store);
        try
        {
            await gateway.CreateAsync(CancellationToken.None);

            var state = await gateway.ReadStateAsync(CancellationToken.None);
            (state.DatabaseName, state.DatabaseExists, state.IsReady).ShouldBe((name, true, true));
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await using var master = new SqlConnection(new SqlConnectionStringBuilder(api.ConnectionString) { InitialCatalog = "master" }.ConnectionString);
            await master.OpenAsync();
            await using var drop = master.CreateCommand();
            drop.CommandText = $"IF DB_ID(N'{name.Replace("'", "''", StringComparison.Ordinal)}') IS NOT NULL BEGIN ALTER DATABASE [{name.Replace("]", "]]", StringComparison.Ordinal)}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name.Replace("]", "]]", StringComparison.Ordinal)}]; END";
            await drop.ExecuteNonQueryAsync();
        }
    }

    /// <summary>
    /// An empty database whose name holds a quote and a closing bracket, already on the server, is found by the existence check
    /// create-database runs: it is not created again (which the server would refuse) but brought to the schema, as the original's
    /// migrations bring whatever catalog the connection names (<c>DatabaseConfig.cs:85-187</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-024")]
    public async Task An_existing_empty_database_with_a_quote_and_a_bracket_is_found_and_brought_to_the_schema()
    {
        var name = new SqlConnectionStringBuilder(api.ConnectionString).InitialCatalog + "_Empty]Odd'Name";
        var quoted = name.Replace("'", "''", StringComparison.Ordinal);
        var bracketed = name.Replace("]", "]]", StringComparison.Ordinal);
        var connectionString = new SqlConnectionStringBuilder(api.ConnectionString) { InitialCatalog = name }.ConnectionString;
        var masterConnection = new SqlConnectionStringBuilder(api.ConnectionString) { InitialCatalog = "master" }.ConnectionString;
        await using (var master = new SqlConnection(masterConnection))
        {
            await master.OpenAsync();
            await using var create = master.CreateCommand();
            create.CommandText = $"IF DB_ID(N'{quoted}') IS NULL CREATE DATABASE [{bracketed}];";
            await create.ExecuteNonQueryAsync();
        }

        await using var store = new DataStore(new DbContextOptionsBuilder<DataStore>().UseSqlServer(connectionString).Options);
        var gateway = new DatabaseSetupGateway(store);
        try
        {
            await gateway.CreateAsync(CancellationToken.None);

            var state = await gateway.ReadStateAsync(CancellationToken.None);
            (state.DatabaseName, state.DatabaseExists, state.IsReady).ShouldBe((name, true, true));
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await using var master = new SqlConnection(masterConnection);
            await master.OpenAsync();
            await using var drop = master.CreateCommand();
            drop.CommandText = $"IF DB_ID(N'{quoted}') IS NOT NULL BEGIN ALTER DATABASE [{bracketed}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{bracketed}]; END";
            await drop.ExecuteNonQueryAsync();
        }
    }

    /// <summary>
    /// A connection string that attaches a file names the file as the database, and the state says it is a file database
    /// (<c>Models/SystemInfoViewModel.cs</c>: <c>IsFileDatabase</c> and the database name from <c>AttachDBFilename</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-024")]
    public async Task A_connection_that_attaches_a_file_names_the_file_as_the_database()
    {
        const string file = @"C:\Data\Deskizr.mdf";
        var connectionString = new SqlConnectionStringBuilder(api.ConnectionString) { AttachDBFilename = file }.ConnectionString;
        await using var store = new DataStore(new DbContextOptionsBuilder<DataStore>().UseSqlServer(connectionString).Options);

        var state = await new DatabaseSetupGateway(store).ReadStateAsync(CancellationToken.None);

        (state.IsFileDatabase, state.DatabaseName, state.DatabaseExists).ShouldBe((true, file, false));
    }

    private static async Task<HttpClient> SignedInClientAsync(WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> host, string userName, string password)
    {
        using var anonymous = host.CreateClient();
        using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userName, Password = password });
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK);
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token);
        return client;
    }

    private async Task<string> EditionAsync()
    {
        await using var connection = new SqlConnection(new SqlConnectionStringBuilder(api.ConnectionString) { InitialCatalog = "master" }.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT CAST(SERVERPROPERTY('Edition') AS nvarchar(128))";
        return (string)(await command.ExecuteScalarAsync())!;
    }

    private async Task<List<string>> LinesAsync(string sql)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync();
        var lines = new List<string>();
        while (await reader.ReadAsync())
        {
            lines.Add(reader.GetString(0));
        }

        return lines;
    }
}

/// <summary>
/// Roadmap item P-024 on the API with the database ready (the demo data seeded at start): create-database is refused, so that no anonymous
/// caller resets an existing user's password or makes anyone administrator through the setup of a running installation (DEV-20, inventory
/// Q-1); a state change from another origin is refused before anything else (DEV-7); with the setup off it is refused as the original's
/// <c>WhenSetupEnabled</c> sends every setup action home.
/// </summary>
public sealed class TicketDeskFirstRunSetupApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskFirstRunSetupApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskFirstRunSetupApiTests>>, IAsyncLifetime
{
    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public Task InitializeAsync()
    {
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true"));
        _ = _host.Server;
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    /// <summary>An existing user name (the original's else branch resets its password and makes it administrator) and a new one: both refused, nothing changed.</summary>
    [Theory]
    [Trait("Item", "P-024")]
    [Trait("Deviation", "DEV-20")]
    [InlineData("user@example.com")]
    [InlineData("admin@example.com")]
    [InlineData("newcomer@example.com")]
    public async Task Create_database_is_refused_once_the_database_is_ready_and_the_user_is_kept(string userName)
    {
        var before = await LinesAsync(UsersSql);
        using var client = Host.CreateClient();

        using var refused = await client.PostAsJsonAsync(
            "/api/first-run-setup/create-database", new CreateDatabase { Email = userName, Password = "Taken-Over1", DisplayName = "Intruder" });

        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await LinesAsync(UsersSql)).ShouldBe(before);
        (await SignInStatusAsync(userName, "Taken-Over1")).ShouldNotBe(HttpStatusCode.OK);
    }

    [Fact]
    [Trait("Item", "P-024")]
    [Trait("Deviation", "DEV-7")]
    public async Task Create_database_from_another_origin_is_refused()
    {
        using var client = Host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/first-run-setup/create-database")
        {
            Content = JsonContent.Create(new CreateDatabase { Email = "user@example.com", Password = "Taken-Over1", DisplayName = "Intruder" }),
        };
        request.Headers.Add("Origin", "https://attacker.example");

        using var refused = await client.SendAsync(request);

        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait("Item", "P-024")]
    public async Task With_setup_disabled_the_setup_is_refused()
    {
        await using var disabled = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true").UseSetting("TicketDesk:SetupEnabled", "false"));
        using var client = disabled.CreateClient();

        using var response = await client.GetAsync("/api/first-run-setup");
        using var refused = await client.PostAsJsonAsync(
            "/api/first-run-setup/create-database", new CreateDatabase { Email = "user@example.com", Password = "Taken-Over1", DisplayName = "Intruder" });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var state = await response.Content.ReadFromJsonAsync<DatabaseStateDto>();
        (state!.SetupEnabled, state.IsDatabaseReady, state.NeedsSetup).ShouldBe((false, true, false));
        refused.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private const string UsersSql = """
        SELECT u.UserName + '|' + u.DisplayName + '|' + COALESCE(u.PasswordHash, '') + '|' + COALESCE(u.SecurityStamp, '') + '|'
          + COALESCE((SELECT STRING_AGG(r.Name, ',') FROM dbo.IdentityUserRoles ur JOIN dbo.IdentityRoles r ON r.Id = ur.RoleId WHERE ur.UserId = u.Id), '')
        FROM dbo.IdentityUsers u ORDER BY u.UserName
        """;

    private async Task<HttpStatusCode> SignInStatusAsync(string userName, string password)
    {
        using var anonymous = Host.CreateClient();
        using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userName, Password = password });
        return signIn.StatusCode;
    }

    private async Task<List<string>> LinesAsync(string sql)
    {
        await using var connection = new SqlConnection(api.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync();
        var lines = new List<string>();
        while (await reader.ReadAsync())
        {
            lines.Add(reader.GetString(0));
        }

        return lines;
    }
}
