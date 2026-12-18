using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-008 on the API, through its real entry point and container on a real database the demo data was seeded into: the
/// ticket center's lists (<c>TicketDesk.Web.Client/Controllers/TicketCenterController.cs</c>, <c>Models/TicketCenterListViewModel.cs</c>,
/// <c>Models/FilterBarViewModel.cs</c>) and the user's list settings. The in-process twin of <c>TicketCenterParityTests</c>, for the
/// mutation check. Every test starts from no user settings.
/// </summary>
public sealed class TicketDeskTicketCenterApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketCenterApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskTicketCenterApiTests>>, IAsyncLifetime
{
    private const string Staff = "staff@example.com";
    private const string Regular = "user@example.com";
    private const string Admin = "admin@example.com";
    private const string RegularId = "17f78f38-fa68-445f-90de-38896140db28";
    private const string StaffId = "72bdddfb-805a-4883-94b9-aa494f5f52dc";

    private static readonly TicketListSortColumnDto[] s_defaultOpenSort =
        [new("TicketStatus", false), new("TargetDate", false), new("DueDate", false), new("LastUpdateDate", true)];

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    public async Task InitializeAsync()
    {
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true"));
        _ = _host.Server; // The start seeds the demo data: the tickets and the demo users.
        await SeedDatabase.ExecuteAsync(api, "DELETE FROM dbo.UserSettings;");
    }

    public async Task DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }

    [Theory]
    [Trait("Item", "P-008")]
    [InlineData(Staff, "unassigned", new[] { "unassigned|Unassigned", "assignedToMe|My Assigned", "mytickets|My Tickets", "opentickets|Open Tickets", "historytickets|Ticket History" }, new[] { 1 })]
    [InlineData(Admin, "unassigned", new[] { "unassigned|Unassigned", "assignedToMe|My Assigned", "mytickets|My Tickets", "opentickets|Open Tickets", "historytickets|Ticket History" }, new[] { 1 })]
    [InlineData(Regular, "mytickets", new[] { "mytickets|My Tickets", "opentickets|Open Tickets", "historytickets|Ticket History" },
        new[] { 1, 2, 4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 24, 26, 28, 30, 32, 34, 36 })]
    public async Task Each_user_gets_the_lists_of_the_role_and_without_a_name_its_first(string userName, string listName, string[] lists, int[] ids)
    {
        using var client = await SignedInClientAsync(userName);

        var list = await GetListAsync(client, null, 1);

        list.ListName.ShouldBe(listName);
        list.Lists.Select(entry => $"{entry.ListName}|{entry.DisplayName}").ShouldBe(lists);
        list.Tickets.Select(ticket => ticket.TicketId).ShouldBe(ids);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task A_row_names_the_owner_and_the_assigned_user_and_the_project()
    {
        using var client = await SignedInClientAsync(Staff);

        var list = await GetListAsync(client, "opentickets", 1);

        list.DisplayProjects.ShouldBeTrue();
        var unassigned = list.Tickets[0];
        (unassigned.TicketId, unassigned.Title, unassigned.ProjectName, unassigned.TicketStatus, unassigned.OwnerName, unassigned.AssignedToName)
            .ShouldBe((1, "Test Unassigned Ticket", "Default", "Active", "Regular User", null));
        (unassigned.TicketType, unassigned.Category, unassigned.Priority, unassigned.TargetDate, unassigned.DueDate, unassigned.IsDue, unassigned.IsOverDue)
            .ShouldBe(("Problem", "Hardware", "Low", null, null, false, false));
        (list.Tickets[2].OwnerName, list.Tickets[2].AssignedToName).ShouldBe(("Admin User", "Admin User"));
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task The_open_tickets_come_twenty_a_page_in_their_default_sort()
    {
        using var client = await SignedInClientAsync(Staff);

        var first = await GetListAsync(client, "opentickets", 1);
        var second = await GetListAsync(client, "OpenTickets", 2);

        (first.Page, first.PageCount, first.TotalItemCount).ShouldBe((1, 2, 36));
        first.SortColumns.ShouldBe(s_defaultOpenSort);
        first.Tickets.Select(ticket => ticket.TicketId).ShouldBe([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 15, 16, 17, 18, 19, 20, 21]);
        second.ListName.ShouldBe("opentickets");
        (second.Page, second.PageCount).ShouldBe((2, 2));
        second.Tickets.Select(ticket => ticket.TicketId).ShouldBe([22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33, 34, 35, 36, 37]);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task The_history_holds_the_closed_tickets_and_my_assigned_the_users_own()
    {
        using var client = await SignedInClientAsync(Admin);

        (await GetListAsync(client, "historytickets", 1)).Tickets.Select(ticket => ticket.TicketId).ShouldBe([13]);
        (await GetListAsync(client, "assignedToMe", 1)).TotalItemCount.ShouldBe(35);
        (await GetListAsync(client, "mytickets", 1)).TotalItemCount.ShouldBe(17);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task A_sort_by_a_column_then_again_reverses_it_and_is_kept()
    {
        using var client = await SignedInClientAsync(Staff);

        var sorted = await SortAsync(client, new SortTicketList("opentickets", 1, "Title", IsMultiSort: false));

        sorted.SortColumns.ShouldBe([new TicketListSortColumnDto("Title", false)]);
        sorted.Tickets.Select(ticket => ticket.TicketId).Take(5).ShouldBe([2, 20, 3, 21, 4]);

        var reversed = await SortAsync(client, new SortTicketList("opentickets", 2, "Title", IsMultiSort: false));

        reversed.SortColumns.ShouldBe([new TicketListSortColumnDto("Title", true)]);
        reversed.Page.ShouldBe(2);
        (await GetListAsync(client, "opentickets", 1)).Tickets.Select(ticket => ticket.TicketId).Take(5).ShouldBe([1, 37, 19, 36, 18]);
    }

    [Theory]
    [Trait("Item", "P-008")]
    [InlineData("TicketId", false, new[] { 1, 2, 3 })]
    [InlineData("TicketId", true, new[] { 37, 36, 35 })]
    [InlineData("Category", false, new[] { 1, 3, 5 })]
    [InlineData("TicketType", false, new[] { 1, 2, 4 })]
    [InlineData("CreatedDate", false, new[] { 1, 2, 3 })]
    [InlineData("LastUpdateDate", false, new[] { 37, 36, 35 })]
    public async Task Each_column_sorts_by_its_value(string column, bool twice, int[] first)
    {
        using var client = await SignedInClientAsync(Staff);
        await SortAsync(client, new SortTicketList("opentickets", 1, column, IsMultiSort: false));
        if (twice)
        {
            await SortAsync(client, new SortTicketList("opentickets", 1, column, IsMultiSort: false));
        }

        var multi = await SortAsync(client, new SortTicketList("opentickets", 1, "TicketId", IsMultiSort: true));

        multi.Tickets.Select(ticket => ticket.TicketId).Take(3).ShouldBe(first);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task A_multi_sort_adds_a_column_takes_one_out_and_never_the_last()
    {
        using var client = await SignedInClientAsync(Staff);

        (await SortAsync(client, new SortTicketList("opentickets", 1, "Title", IsMultiSort: true))).SortColumns
            .ShouldBe([.. s_defaultOpenSort, new TicketListSortColumnDto("Title", false)]);
        (await SortAsync(client, new SortTicketList("opentickets", 1, "TicketStatus", IsMultiSort: true))).SortColumns
            .ShouldBe([new("TargetDate", false), new("DueDate", false), new("LastUpdateDate", true), new("Title", false)]);
        await SortAsync(client, new SortTicketList("opentickets", 1, "Owner", IsMultiSort: false));
        (await SortAsync(client, new SortTicketList("opentickets", 1, "Owner", IsMultiSort: true))).SortColumns
            .ShouldBe([new TicketListSortColumnDto("Owner", false)]);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task The_filters_and_the_page_size_change_the_list_and_are_kept()
    {
        using var client = await SignedInClientAsync(Staff);

        var open = await GetListAsync(client, "opentickets", 1);

        open.Filter.ShouldBe(new TicketListFilterDto(20, "Open", "anyone", "anyone", TicketStatusDisabled: true, OwnerDisabled: false, AssignedToDisabled: false));
        open.Owners.ShouldBe([new UserOptionDto(RegularId, "Regular User")]);
        open.AssignedUsers.ShouldBe([new UserOptionDto(StaffId, "HelpDesk User")]);

        (await FilterAsync(client, new FilterTicketList("opentickets", 20, "Any", RegularId, "anyone"))).TotalItemCount.ShouldBe(19);
        var unassigned = await FilterAsync(client, new FilterTicketList("opentickets", 20, null, RegularId, "unassigned"));
        unassigned.Tickets.Select(ticket => ticket.TicketId).ShouldBe([1]);
        unassigned.Filter.ShouldBe(new TicketListFilterDto(20, "Open", RegularId, "unassigned", TicketStatusDisabled: true, OwnerDisabled: false, AssignedToDisabled: false));
        (await FilterAsync(client, new FilterTicketList("opentickets", 20, null, "anyone", StaffId))).TotalItemCount.ShouldBe(0);

        var tens = await FilterAsync(client, new FilterTicketList("opentickets", 10, null, "anyone", "anyone"));

        (tens.Page, tens.PageCount, tens.TotalItemCount, tens.Tickets.Length).ShouldBe((1, 4, 36, 10));
        (await GetListAsync(client, "opentickets", 1)).Filter.ShouldBe(new TicketListFilterDto(10, "Open", "anyone", "anyone", true, false, false));
    }

    [Theory]
    [Trait("Item", "P-008")]
    [InlineData("Closed", "Closed", 0)]
    [InlineData("Any", "Any", 1)]
    [InlineData("Active", "Active", 1)]
    [InlineData("Resolved", "Resolved", 0)]
    [InlineData("Open", "Open", 1)]
    public async Task The_status_filter_selects_by_status(string status, string shown, int total)
    {
        using var client = await SignedInClientAsync(Staff);

        var list = await FilterAsync(client, new FilterTicketList("unassigned", 20, status, null, "anyone"));

        list.Filter.ShouldBe(new TicketListFilterDto(20, shown, "anyone", "unassigned", TicketStatusDisabled: false, OwnerDisabled: false, AssignedToDisabled: true));
        list.TotalItemCount.ShouldBe(total);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task Reset_lists_brings_back_the_default_lists()
    {
        using var client = await SignedInClientAsync(Staff);
        await SortAsync(client, new SortTicketList("opentickets", 1, "Title", IsMultiSort: false));
        await FilterAsync(client, new FilterTicketList("opentickets", 10, null, RegularId, "anyone"));

        using var response = await client.PostAsync("/api/tickets/reset-user-lists", null);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var open = await GetListAsync(client, "opentickets", 1);
        open.SortColumns.ShouldBe(s_defaultOpenSort);
        open.Filter.ShouldBe(new TicketListFilterDto(20, "Open", "anyone", "anyone", true, false, false));
    }

    [Theory]
    [Trait("Item", "P-008")]
    [InlineData("NullSoft", 0)]
    [InlineData("Default", 36)]
    public async Task The_lists_hold_only_the_tickets_of_the_selected_project(string project, int total)
    {
        await SeedDatabase.ExecuteAsync(api, $"""
            INSERT INTO dbo.UserSettings (UserId, ListSettingsJson, SelectedProjectId)
            SELECT N'{StaffId}', NULL, ProjectId FROM dbo.Projects WHERE ProjectName = N'{project}';
            """);
        using var client = await SignedInClientAsync(Staff);

        (await GetListAsync(client, "opentickets", 1)).TotalItemCount.ShouldBe(total);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task A_selected_project_that_no_longer_exists_selects_every_project()
    {
        await SeedDatabase.ExecuteAsync(api, $"INSERT INTO dbo.UserSettings (UserId, ListSettingsJson, SelectedProjectId) VALUES (N'{StaffId}', NULL, 999999);");
        using var client = await SignedInClientAsync(Staff);

        (await GetListAsync(client, "opentickets", 1)).TotalItemCount.ShouldBe(36);
    }

    [Fact]
    [Trait("Item", "P-008")]
    public async Task A_pending_user_is_refused()
    {
        await SeedDatabase.ExecuteAsync(api, $"""
            IF NOT EXISTS (SELECT 1 FROM dbo.IdentityUsers WHERE UserName = N'p008-pending')
            BEGIN
                DECLARE @id nvarchar(128) = CONVERT(nvarchar(128), NEWID());
                INSERT INTO dbo.IdentityUsers (Id, DisplayName, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed,
                    TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName)
                SELECT @id, N'Pending Lister', N'p008-pending@elsewhere.test', 0, PasswordHash, SecurityStamp, NULL, 0, 0, NULL, 1, 0, N'p008-pending'
                FROM dbo.IdentityUsers WHERE UserName = N'user@example.com';
                INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT @id, Id FROM dbo.IdentityRoles WHERE Name = N'{TicketDeskRoles.PendingUsers}';
            END
            """);
        using var client = await SignedInClientAsync("p008-pending");

        using var response = await client.GetAsync("/api/tickets/list?page=1");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    /// <summary>The refusals of the port's API, each with its reason (the original fails on a null reference or on its query).</summary>
    [Theory]
    [Trait("Item", "P-008")]
    [InlineData("GET", "/api/tickets/list?listName=opentickets&page=0", null, HttpStatusCode.BadRequest, "The page number must be 1 or more.")]
    [InlineData("GET", "/api/tickets/list?listName=unassigned&page=1", null, HttpStatusCode.NotFound, "No list 'unassigned'.")]
    [InlineData("POST", "/api/tickets/filter", """{"listName":"opentickets","pageSize":0}""", HttpStatusCode.BadRequest, "The page size must be 1 or more.")]
    [InlineData("POST", "/api/tickets/filter", """{"listName":"unassigned","pageSize":10}""", HttpStatusCode.NotFound, "No list 'unassigned'.")]
    [InlineData("POST", "/api/tickets/sort", """{"listName":"opentickets","page":1,"columnName":"Details"}""", HttpStatusCode.BadRequest, "No column 'Details' to sort by.")]
    [InlineData("POST", "/api/tickets/sort", """{"listName":"unassigned","page":1,"columnName":"Title"}""", HttpStatusCode.NotFound, "No list 'unassigned'.")]
    public async Task A_page_a_list_a_page_size_or_a_column_that_does_not_exist_is_refused(string method, string route, string? body, HttpStatusCode status, string title)
    {
        using var client = await SignedInClientAsync(Regular);
        using var request = new HttpRequestMessage(new HttpMethod(method), route)
        {
            Content = body is null ? null : new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
        };

        using var response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(status);
        (await response.Content.ReadFromJsonAsync<Microsoft.AspNetCore.Mvc.ProblemDetails>())!.Title.ShouldBe(title);
    }

    /// <summary>
    /// Settings the original stored (<c>UserTicketListSettingsCollection.Serialized</c>, Json.NET): a status filter's value as the enum's
    /// number, a filter that excludes a value, a sort on any column of the ticket and its own page size.
    /// </summary>
    [Fact]
    [Trait("Item", "P-008")]
    public async Task Settings_the_original_stored_are_read()
    {
        const string Status = "TicketDesk.Domain.Model.TicketStatus, TicketDesk.Domain, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";
        var lists = $$"""
            [{"ListName":"mytickets","ListDisplayName":"My Tickets","ListMenuDisplayOrder":0,"ItemsPerPage":20,
              "SortColumns":[{"SortDirection":1,"ColumnName":"LastUpdateDate","ColumnFriendlyName":"Last Update Date"}],
              "FilterColumns":[{"UseEqualityComparison":false,"ColumnName":"TicketStatus","ColumnValue":3,"ColumnValueType":"{{Status}}"},
                               {"UseEqualityComparison":true,"ColumnName":"Owner","ColumnValue":"{{RegularId}}","ColumnValueType":"System.String, mscorlib"}],
              "DisabledFilterColumnNames":["Owner"]},
             {"ListName":"opentickets","ListDisplayName":"Open Tickets","ListMenuDisplayOrder":1,"ItemsPerPage":5,
              "SortColumns":[{"SortDirection":1,"ColumnName":"ProjectId","ColumnFriendlyName":"Project Id"},{"SortDirection":0,"ColumnName":"TicketId","ColumnFriendlyName":"Ticket Id"}],
              "FilterColumns":[{"UseEqualityComparison":false,"ColumnName":"TicketStatus","ColumnValue":3,"ColumnValueType":"{{Status}}"},
                               {"UseEqualityComparison":false,"ColumnName":"Owner","ColumnValue":"{{RegularId}}","ColumnValueType":"System.String, mscorlib"}],
              "DisabledFilterColumnNames":["TicketStatus"]},
             {"ListName":"historytickets","ListDisplayName":"Ticket History","ListMenuDisplayOrder":2,"ItemsPerPage":20,
              "SortColumns":[{"SortDirection":0,"ColumnName":"TicketStatus","ColumnFriendlyName":"Ticket Status"}],
              "FilterColumns":[{"UseEqualityComparison":true,"ColumnName":"TicketStatus","ColumnValue":"Closed","ColumnValueType":"{{Status}}"}],
              "DisabledFilterColumnNames":["TicketStatus"]}]
            """;
        await SeedDatabase.ExecuteAsync(api, $"INSERT INTO dbo.UserSettings (UserId, ListSettingsJson, SelectedProjectId) VALUES (N'{RegularId}', N'{lists}', NULL);");
        using var client = await SignedInClientAsync(Regular);

        var open = await GetListAsync(client, "opentickets", 1);

        (open.TotalItemCount, open.PageCount).ShouldBe((17, 4));
        open.Tickets.Select(ticket => ticket.TicketId).ShouldBe([3, 5, 7, 9, 11]);
        open.Filter.ShouldBe(new TicketListFilterDto(5, "Open", RegularId, "anyone", TicketStatusDisabled: true, OwnerDisabled: false, AssignedToDisabled: false));
    }

    /// <summary>The owner's and the assigned user's names come from the user display name cache, which keeps them 15 minutes (X-16).</summary>
    [Fact]
    [Trait("Item", "P-008")]
    public async Task A_new_display_name_shows_only_once_the_cache_expired()
    {
        using var client = await SignedInClientAsync(Staff);
        (await GetListAsync(client, "unassigned", 1)).Tickets[0].OwnerName.ShouldBe("Regular User");

        await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.IdentityUsers SET DisplayName = N'Renamed User' WHERE Id = N'{RegularId}';");
        try
        {
            (await GetListAsync(client, "unassigned", 1)).Tickets[0].OwnerName.ShouldBe("Regular User");
        }
        finally
        {
            await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.IdentityUsers SET DisplayName = N'Regular User' WHERE Id = N'{RegularId}';");
        }
    }

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host ?? throw new InvalidOperationException("Not initialized.");

    private static async Task<TicketListDto> GetListAsync(HttpClient client, string? listName, int page)
    {
        using var response = await client.GetAsync($"/api/tickets/list?{(listName is null ? string.Empty : $"listName={listName}&")}page={page}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<TicketListDto>())!;
    }

    private static async Task<TicketListDto> SortAsync(HttpClient client, SortTicketList command)
    {
        using var response = await client.PostAsJsonAsync("/api/tickets/sort", command);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<TicketListDto>())!;
    }

    private static async Task<TicketListDto> FilterAsync(HttpClient client, FilterTicketList command)
    {
        using var response = await client.PostAsJsonAsync("/api/tickets/filter", command);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<TicketListDto>())!;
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
}
