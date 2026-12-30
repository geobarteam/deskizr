using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-019 on the API, through its real entry point and container on a real database the demo data was seeded into: the
/// application settings (<c>TicketDesk.Web.Client/Controllers/ApplicationSettingsController.cs</c>), for administrators only, the form
/// posted as JSON (DEV-7), without the default logon domain (DEV-8). The in-process twin of <c>ApplicationSettingsParityTests</c>, for the
/// mutation check. Every test starts from the demo data's settings.
/// </summary>
public sealed class TicketDeskApplicationSettingsApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskApplicationSettingsApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskApplicationSettingsApiTests>>, IAsyncLifetime
{
    private const string Admin = "admin@example.com";
    private const string Address = "/api/admin/application-settings";

    private const string RestoreSql = """
        INSERT INTO dbo.ApplicationSettings (ApplicationName) SELECT N'TicketDesk' WHERE NOT EXISTS (SELECT 1 FROM dbo.ApplicationSettings);
        UPDATE dbo.ApplicationSettings SET
            PermissionsSettingsJson = N'{"AllowInternalUsersToEditPriority":false,"AllowInternalUsersToEditTags":true,"AllowInternalUsersToSetAssigned":false,"AllowInternalUsersToSetOwner":false}',
            SelectListSettingsJson = N'{"CategoryList":["Software","Hardware","Network"],"PriorityList":["High","Medium","Low"],"TicketTypesList":["Problem","Question","Request"]}',
            SecuritySettingsJson = N'{"DefaultNewUserRoles":["TdPendingUsers"],"DefaultLogonDomain":null}',
            ClientSettingsJson = N'{"Settings":{}}'
        WHERE ApplicationName = N'TicketDesk';
        """;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    public async Task InitializeAsync()
    {
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true"));
        _ = _host.Server; // The start seeds the demo data: the settings, the roles and the demo users.
        await SeedDatabase.ExecuteAsync(api, RestoreSql);
    }

    public async Task DisposeAsync()
    {
        await SeedDatabase.ExecuteAsync(api, RestoreSql);
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    [Fact]
    [Trait("Item", "P-019")]
    public async Task The_page_reads_the_stored_settings_and_every_role()
    {
        using var client = await SignedInClientAsync(Admin);
        await SeedDatabase.ExecuteAsync(api, """UPDATE dbo.ApplicationSettings SET ClientSettingsJson = N'{"Settings":{"DefaultTextEditorType":"pagedown"}}';""");

        var page = await client.GetFromJsonAsync<ApplicationSettingsDto>(Address);

        page!.Settings.ShouldBe(new ApplicationSettingsForm
        {
            AllowInternalUsersToEditPriority = false,
            AllowInternalUsersToEditTags = true,
            AllowInternalUsersToSetOwner = false,
            AllowInternalUsersToSetAssigned = false,
            DefaultTextEditorType = "pagedown",
            TicketTypes = ["Problem", "Question", "Request"],
            Categories = ["Software", "Hardware", "Network"],
            Priorities = ["High", "Medium", "Low"],
            DefaultRoles = ["TdPendingUsers"],
        }, new ApplicationSettingsFormComparer());
        page.Roles.Select(role => $"{role.Name}|{role.DisplayName}").Order(StringComparer.Ordinal).ShouldBe([
            "TdAdministrators|Administrator", "TdHelpDeskUsers|Help Desk Staff", "TdInternalUsers|Internal User", "TdPendingUsers|Pending Approval"]);
    }

    [Fact]
    [Trait("Item", "P-019")]
    public async Task Without_a_stored_editor_the_page_reads_summernote()
    {
        using var client = await SignedInClientAsync(Admin);

        var page = await client.GetFromJsonAsync<ApplicationSettingsDto>(Address);

        page!.Settings.DefaultTextEditorType.ShouldBe("summernote");
    }

    [Fact]
    [Trait("Item", "P-019")]
    public async Task A_save_stores_each_part_and_answers_the_page_again()
    {
        using var client = await SignedInClientAsync(Admin);
        await SeedDatabase.ExecuteAsync(api, """
            UPDATE dbo.ApplicationSettings SET SecuritySettingsJson = N'{"DefaultNewUserRoles":["TdPendingUsers"],"DefaultLogonDomain":"CORP"}',
                ClientSettingsJson = N'{"Settings":{"DefaultSiteRootUrl":"https://help.example.com/"}}';
            """);

        using var response = await client.PostAsJsonAsync(Address, new ApplicationSettingsForm
        {
            AllowInternalUsersToEditPriority = true,
            AllowInternalUsersToEditTags = false,
            AllowInternalUsersToSetOwner = true,
            AllowInternalUsersToSetAssigned = true,
            DefaultTextEditorType = "pagedown",
            TicketTypes = ["Incident"],
            Categories = ["Software", "Billing"],
            Priorities = [],
            DefaultRoles = ["TdInternalUsers"],
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await response.Content.ReadFromJsonAsync<ApplicationSettingsDto>();
        page!.Settings.Categories.ShouldBe(["Software", "Billing"]);
        page.Settings.DefaultRoles.ShouldBe(["TdInternalUsers", "TdPendingUsers"]);
        page.Roles.Length.ShouldBe(4);
        (await SeedDatabase.LinesAsync(api, """
            SELECT JSON_VALUE(PermissionsSettingsJson, '$.AllowInternalUsersToEditPriority') + N'|' + JSON_VALUE(PermissionsSettingsJson, '$.AllowInternalUsersToEditTags')
                + N'|' + JSON_VALUE(PermissionsSettingsJson, '$.AllowInternalUsersToSetAssigned') + N'|' + JSON_VALUE(PermissionsSettingsJson, '$.AllowInternalUsersToSetOwner')
                + N'|' + JSON_VALUE(ClientSettingsJson, '$.Settings.DefaultTextEditorType') + N'|' + JSON_VALUE(ClientSettingsJson, '$.Settings.DefaultSiteRootUrl')
                + N'|' + JSON_VALUE(SecuritySettingsJson, '$.DefaultLogonDomain')
                + N'|' + JSON_QUERY(SelectListSettingsJson, '$.TicketTypesList') + N'|' + JSON_QUERY(SelectListSettingsJson, '$.PriorityList')
                + N'|' + JSON_QUERY(SecuritySettingsJson, '$.DefaultNewUserRoles')
            FROM dbo.ApplicationSettings WHERE ApplicationName = N'TicketDesk';
            """)).ShouldBe(["""true|false|true|true|pagedown|https://help.example.com/|CORP|["Incident"]|[]|["TdInternalUsers","TdPendingUsers"]"""]);
    }

    [Fact]
    [Trait("Item", "P-019")]
    public async Task A_save_without_stored_settings_stores_them()
    {
        using var client = await SignedInClientAsync(Admin);
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM dbo.ApplicationSettings;");

        using var response = await client.PostAsJsonAsync(Address, new ApplicationSettingsForm { DefaultTextEditorType = "pagedown", Categories = ["Billing"] });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await SeedDatabase.LinesAsync(api, """
            SELECT ApplicationName + N'|' + JSON_VALUE(ClientSettingsJson, '$.Settings.DefaultTextEditorType') + N'|' + JSON_QUERY(SelectListSettingsJson, '$.CategoryList')
            FROM dbo.ApplicationSettings;
            """)).ShouldBe(["""TicketDesk|pagedown|["Billing"]"""]);
    }

    [Theory]
    [Trait("Item", "P-019")]
    [InlineData("staff@example.com", "GET")]
    [InlineData("staff@example.com", "POST")]
    [InlineData("user@example.com", "GET")]
    [InlineData("user@example.com", "POST")]
    public async Task A_user_who_is_no_administrator_is_refused(string userName, string method)
    {
        using var client = await SignedInClientAsync(userName);
        using var request = new HttpRequestMessage(new HttpMethod(method), Address);
        request.Content = method == "POST" ? JsonContent.Create(new ApplicationSettingsForm { DefaultTextEditorType = "pagedown" }) : null;

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await SeedDatabase.LinesAsync(api, "SELECT ClientSettingsJson FROM dbo.ApplicationSettings;")).ShouldBe(["""{"Settings":{}}"""]);
    }

    private async Task<HttpClient> SignedInClientAsync(string userName)
    {
        using var anonymous = Host.CreateClient();
        using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userName, Password = "123456" });
        signIn.EnsureSuccessStatusCode();
        var client = Host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token);
        return client;
    }

    /// <summary>Two forms are the same when every value and every list, in its order, is.</summary>
    private sealed class ApplicationSettingsFormComparer : IEqualityComparer<ApplicationSettingsForm>
    {
        public bool Equals(ApplicationSettingsForm? x, ApplicationSettingsForm? y) => Text(x) == Text(y);

        public int GetHashCode(ApplicationSettingsForm obj) => Text(obj).GetHashCode(StringComparison.Ordinal);

        private static string Text(ApplicationSettingsForm? form) => form is null ? string.Empty : string.Join(
            "|",
            form.AllowInternalUsersToEditPriority,
            form.AllowInternalUsersToEditTags,
            form.AllowInternalUsersToSetOwner,
            form.AllowInternalUsersToSetAssigned,
            form.DefaultTextEditorType,
            string.Join(",", form.TicketTypes),
            string.Join(",", form.Categories),
            string.Join(",", form.Priorities),
            string.Join(",", form.DefaultRoles));
    }
}
