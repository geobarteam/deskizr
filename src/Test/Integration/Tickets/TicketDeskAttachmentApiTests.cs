using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Mvc.Testing;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-015 on the API, through its real entry point and container on a real database the demo data was seeded into, its file
/// store in a folder of its own: the upload, the removal of a pending file, the attachment info, the download, the files attached on create
/// and by Edit Attachments, demo mode and the refusals (BR-12: the pending user on every endpoint, Edit Attachments on a closed ticket;
/// DEV-35: names out of the ticket's folder). The in-process twin of <c>AttachmentParityTests</c> and <c>AttachmentUploadParityTests</c>.
/// </summary>
public sealed class TicketDeskAttachmentApiTests(ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskAttachmentApiTests> api)
    : IClassFixture<ApiFixture<Deskizr.Host.TicketDesk.Api.Program, TicketDeskAttachmentApiTests>>, IAsyncLifetime
{
    private const string Staff = "staff@example.com";
    private const string Admin = "admin@example.com";
    private const string Pending = "p015-pending@example.com";
    private const string Regular = "user@example.com";

    private readonly string _fileStore = Path.Combine(Path.GetTempPath(), $"deskizr-p015-{Guid.NewGuid():N}");

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _demoHost;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program>? _host;

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> Host => _host!;

    private string Pendings => Path.Combine(_fileStore, "ticketdesk-attachments", "pending");

    public async Task InitializeAsync()
    {
        _demoHost = DemoHost();
        _ = _demoHost.Server; // The start seeds the demo data: the tickets and the demo users.
        _host = api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "false").UseSetting("TicketDesk:FileStorePath", _fileStore));
        api.Clock.Advance(TimeSpan.FromDays(1));
        await SeedDatabase.ExecuteAsync(api, $"""
            IF OBJECT_ID(N'dbo.p015_Tickets', N'U') IS NOT NULL DROP TABLE dbo.p015_Tickets;
            SELECT TicketId, TicketStatus, LastUpdateBy, LastUpdateDate INTO dbo.p015_Tickets FROM dbo.Tickets;
            DELETE FROM dbo.TicketEventNotifications;
            DELETE FROM dbo.TicketSubscribers;
            IF NOT EXISTS (SELECT 1 FROM dbo.IdentityUsers WHERE UserName = N'{Pending}')
            BEGIN
                DECLARE @pending nvarchar(128) = CONVERT(nvarchar(128), NEWID());
                INSERT INTO dbo.IdentityUsers (Id, DisplayName, Email, EmailConfirmed, PasswordHash, SecurityStamp, PhoneNumber, PhoneNumberConfirmed,
                    TwoFactorEnabled, LockoutEndDateUtc, LockoutEnabled, AccessFailedCount, UserName)
                SELECT @pending, N'Pending User', N'{Pending}', 0, PasswordHash, SecurityStamp, NULL, 0, 0, NULL, 1, 0, N'{Pending}'
                FROM dbo.IdentityUsers WHERE UserName = N'{Regular}';
                INSERT INTO dbo.IdentityUserRoles (UserId, RoleId) SELECT @pending, Id FROM dbo.IdentityRoles WHERE Name = N'{TicketDeskRoles.PendingUsers}';
            END
            """);
    }

    public async Task DisposeAsync()
    {
        await SeedDatabase.ExecuteAsync(api, """
            DELETE FROM dbo.TicketEventNotifications;
            DELETE FROM dbo.TicketEvents WHERE ForActivity NOT IN (32768, 65536);
            DELETE FROM dbo.TicketSubscribers;
            DELETE FROM dbo.TicketTags WHERE TicketId NOT IN (SELECT TicketId FROM dbo.p015_Tickets);
            DELETE FROM dbo.TicketEvents WHERE TicketId NOT IN (SELECT TicketId FROM dbo.p015_Tickets);
            DELETE FROM dbo.Tickets WHERE TicketId NOT IN (SELECT TicketId FROM dbo.p015_Tickets);
            UPDATE t SET t.TicketStatus = s.TicketStatus, t.LastUpdateBy = s.LastUpdateBy, t.LastUpdateDate = s.LastUpdateDate
            FROM dbo.Tickets t JOIN dbo.p015_Tickets s ON s.TicketId = t.TicketId;
            DROP TABLE dbo.p015_Tickets;
            """);
        foreach (var factory in new[] { _host, _demoHost })
        {
            if (factory is not null)
            {
                await factory.DisposeAsync();
            }
        }

        if (Directory.Exists(_fileStore))
        {
            Directory.Delete(_fileStore, recursive: true);
        }
    }

    [Fact]
    [Trait("Item", "P-015")]
    public async Task An_upload_is_kept_pending_under_the_forms_id_and_its_removal_deletes_it()
    {
        using var client = await SignedInClientAsync(Host, Staff);
        var tempId = Guid.NewGuid();

        using var notes = await client.PostAsJsonAsync("/api/file/upload", new AttachmentUpload(tempId, "notes.txt", Encoding.UTF8.GetBytes("Some notes.")));
        using var plan = await client.PostAsJsonAsync("/api/file/upload", new AttachmentUpload(tempId, "plan.txt", Encoding.UTF8.GetBytes("A plan.")));

        (notes.StatusCode, plan.StatusCode).ShouldBe((HttpStatusCode.OK, HttpStatusCode.OK));
        (await notes.Content.ReadAsStringAsync()).ShouldBe("""{"message":""}""");
        PendingFiles().ShouldBe([$"notes.txt.{tempId}", $"plan.txt.{tempId}"]);
        (await File.ReadAllTextAsync(Path.Combine(Pendings, $"notes.txt.{tempId}"))).ShouldBe("Some notes.");

        using var removed = await client.PostAsJsonAsync("/api/file/delete", new DeletePendingAttachment(tempId, "plan.txt"));
        using var removedAgain = await client.PostAsJsonAsync("/api/file/delete", new DeletePendingAttachment(tempId, "plan.txt"));

        (removed.StatusCode, removedAgain.StatusCode).ShouldBe((HttpStatusCode.OK, HttpStatusCode.OK));
        (await removed.Content.ReadAsStringAsync()).ShouldBe("""{"message":""}""");
        PendingFiles().ShouldBe([$"notes.txt.{tempId}"]);
    }

    [Fact]
    [Trait("Item", "P-015")]
    public async Task An_upload_in_demo_mode_stores_nothing()
    {
        using var client = await SignedInClientAsync(_demoHost!, Staff);

        using var response = await client.PostAsJsonAsync("/api/file/upload", new AttachmentUpload(Guid.NewGuid(), "notes.txt", Encoding.UTF8.GetBytes("Some notes.")));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        PendingFiles().ShouldBeEmpty();
    }

    /// <summary>DEV-35: a file name that is no plain name (a folder separator, <c>..</c>) is refused on the upload, the removal and the download; a name with no file is not found.</summary>
    [Theory]
    [Trait("Item", "P-015")]
    [InlineData("..\\secret.txt")]
    [InlineData("../secret.txt")]
    [InlineData("..")]
    [InlineData("sub\\secret.txt")]
    [InlineData("")]
    public async Task DEV35_a_name_that_is_no_plain_file_name_is_refused(string fileName)
    {
        using var client = await SignedInClientAsync(Host, Staff);
        var id = await TicketIdAsync("Test Ticket D");
        var tempId = Guid.NewGuid();
        Directory.CreateDirectory(Pendings);
        Directory.CreateDirectory(AttachmentFolder(id));
        await File.WriteAllTextAsync(Path.Combine(_fileStore, "ticketdesk-attachments", $"secret.txt.{tempId}"), "Hidden-42");
        await File.WriteAllTextAsync(Path.Combine(_fileStore, "ticketdesk-attachments", "secret.txt"), "Hidden-42");

        using var upload = await client.PostAsJsonAsync("/api/file/upload", new AttachmentUpload(tempId, fileName, [1]));
        using var delete = await client.PostAsJsonAsync("/api/file/delete", new DeletePendingAttachment(tempId, fileName));
        using var download = await client.GetAsync($"/api/file/{id}/{Uri.EscapeDataString(fileName)}");

        (upload.StatusCode, delete.StatusCode, download.StatusCode).ShouldBe((HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.NotFound));
        (await download.Content.ReadAsStringAsync()).ShouldNotContain("Hidden-42");
        (await delete.Content.ReadAsStringAsync()).ShouldContain("\"title\":\"No file ");
        (await upload.Content.ReadAsStringAsync()).ShouldContain("\"title\":\"No file ");
        File.Exists(Path.Combine(_fileStore, "ticketdesk-attachments", $"secret.txt.{tempId}")).ShouldBeTrue();
        Directory.EnumerateFiles(_fileStore, "*", SearchOption.AllDirectories).Count().ShouldBe(2);
    }

    [Fact]
    [Trait("Item", "P-015")]
    public async Task An_attached_file_downloads_as_bytes_and_the_info_lists_the_tickets_files()
    {
        using var client = await SignedInClientAsync(Host, Staff);
        var id = await TicketIdAsync("Test Ticket D");
        var folder = AttachmentFolder(id);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "notes.txt"), "Some notes.");
        await File.WriteAllBytesAsync(Path.Combine(folder, "photo.png"), [1, 2, 3, 4]);
        await File.WriteAllBytesAsync(Path.Combine(folder, "data.unknownext"), [1]);

        using var download = await client.GetAsync($"/api/file/{id}/notes.txt");
        using var missing = await client.GetAsync($"/api/file/{id}/missing.txt");
        var info = await client.GetFromJsonAsync<AttachmentInfoDto[]>($"/api/file/get-attachments-info?id={id}");
        var none = await client.GetFromJsonAsync<AttachmentInfoDto[]>("/api/file/get-attachments-info?id=999999");

        download.StatusCode.ShouldBe(HttpStatusCode.OK);
        download.Content.Headers.ContentType!.MediaType.ShouldBe("application/octet-stream");
        // DEV-49 (security review of 2026-12-20, F-8): a download, never shown in the browser, with the file's name.
        (download.Content.Headers.ContentDisposition?.DispositionType, download.Content.Headers.ContentDisposition?.FileName).ShouldBe(("attachment", "notes.txt"));
        (await download.Content.ReadAsStringAsync()).ShouldBe("Some notes.");
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await missing.Content.ReadAsStringAsync()).ShouldContain("\"title\":\"No file missing.txt.\"");
        info.ShouldBe([
            new AttachmentInfoDto("data.unknownext", 1, true, "application/octet-stream", $"/api/file/{id}/data.unknownext"),
            new AttachmentInfoDto("notes.txt", 11, true, "text/plain", $"/api/file/{id}/notes.txt"),
            new AttachmentInfoDto("photo.png", 4, true, "image/png", $"/api/file/{id}/photo.png"),
        ]);
        none.ShouldBeEmpty();
    }

    /// <summary>DEV-49: a file name with a space and a letter outside ASCII keeps its name in the download's header (RFC 6266 <c>filename*</c>).</summary>
    [Fact]
    [Trait("Item", "P-015")]
    [Trait("Deviation", "DEV-49")]
    public async Task A_file_name_with_a_space_and_an_accented_letter_downloads_under_its_own_name()
    {
        const string FileName = "rapport été.txt";
        using var client = await SignedInClientAsync(Host, Staff);
        var id = await TicketIdAsync("Test Ticket D");
        var folder = AttachmentFolder(id);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, FileName), "Rapport.");

        using var download = await client.GetAsync($"/api/file/{id}/{Uri.EscapeDataString(FileName)}");

        download.StatusCode.ShouldBe(HttpStatusCode.OK);
        var disposition = download.Content.Headers.ContentDisposition.ShouldNotBeNull();
        (disposition.DispositionType, disposition.FileNameStar).ShouldBe(("attachment", FileName));
        (await download.Content.ReadAsStringAsync()).ShouldBe("Rapport.");
    }

    [Fact]
    [Trait("Item", "P-015")]
    public async Task A_new_ticket_takes_the_forms_pending_files()
    {
        using var client = await SignedInClientAsync(Host, Staff);
        var tempId = Guid.NewGuid();
        var other = Guid.NewGuid();
        await UploadAsync(client, tempId, "notes.txt", "Some notes.");
        await UploadAsync(client, other, "other.txt", "Another form's.");

        using var response = await client.PostAsJsonAsync("/api/ticket/new", new NewTicket
        {
            ProjectId = await ProjectIdAsync(),
            Title = "P015 Printer jam",
            TicketType = "Problem",
            Category = "Hardware",
            Details = "The printer jams.",
            IsHtml = true,
            TempId = tempId,
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var id = (await response.Content.ReadFromJsonAsync<CreatedTicketDto>())!.TicketId;
        Directory.EnumerateFiles(AttachmentFolder(id)).Select(Path.GetFileName).ShouldBe(["notes.txt"]);
        PendingFiles().ShouldBe([$"other.txt.{other}"]);
        (await GetTicketAsync(client, id)).Files.ShouldBe(["notes.txt"]);
    }

    /// <summary>
    /// Edit Attachments: the removed files deleted, the pending ones moved in, one numbered where the name is taken, and the event with the
    /// comment and both lists (<c>TicketActivityController.cs:164-207</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task Edit_Attachments_deletes_the_removed_files_attaches_the_pending_ones_and_records_both()
    {
        using var client = await SignedInClientAsync(Host, Admin);
        var id = await TicketIdAsync("Test Ticket B");
        var folder = AttachmentFolder(id);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "notes.txt"), "Some notes.");
        await File.WriteAllTextAsync(Path.Combine(folder, "old.txt"), "Old.");
        await File.WriteAllTextAsync(Path.Combine(folder, "keep.txt"), "Keep.");
        var tempId = Guid.NewGuid();
        await UploadAsync(client, tempId, "notes.txt", "Newer notes.");
        await UploadAsync(client, tempId, "plan.txt", "A plan.");

        using var response = await client.PostAsJsonAsync(
            $"/api/ticket/{id}/activity/ModifyAttachments", new TicketActivityValues("Files changed", null, null, false, null, tempId, "old.txt,keep2.txt"));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        Directory.EnumerateFiles(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal).ShouldBe(["keep.txt", "notes(1).txt", "notes.txt", "plan.txt"]);
        (await File.ReadAllTextAsync(Path.Combine(folder, "notes(1).txt"))).ShouldBe("Newer notes.");
        PendingFiles().ShouldBeEmpty();
        (await SeedDatabase.LinesAsync(api, $"SELECT EventDescription + N'|' + Comment + N'|' + CONVERT(nvarchar(1), IsHtml) FROM dbo.TicketEvents WHERE TicketId = {id} AND ForActivity = 8192;"))
            .ShouldBe([
                "modified ticket attachments|Files changed\r\n<dl><dt>\r\nRemoved Files:\r\n</dt>\r\n<dd>    old.txt</dd>\r\n<dd>    keep2.txt</dd>\r\n</dl>\r\n\r\n<dl><dt>\r\nNew files:\r\n</dt>\r\n<dd>    notes.txt</dd>\r\n<dd>    plan.txt</dd>\r\n</dl>\r\n|0"]);
        (await GetTicketAsync(client, id)).Events[0].EventByName.ShouldBe("Admin User");
    }

    /// <summary>Without a change of files, the event carries the comment as written, or nothing.</summary>
    [Theory]
    [Trait("Item", "P-015")]
    [InlineData("Just a note", "Just a note")]
    [InlineData(null, "")]
    public async Task Edit_Attachments_without_files_records_the_comment_alone(string? comment, string recorded)
    {
        using var client = await SignedInClientAsync(Host, Admin);
        var id = await TicketIdAsync("Test Ticket A");

        using var response = await client.PostAsJsonAsync($"/api/ticket/{id}/activity/ModifyAttachments", new TicketActivityValues(comment, null, null, false, null, Guid.NewGuid()));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SeedDatabase.LinesAsync(api, $"SELECT N'[' + ISNULL(Comment, N'') + N']' FROM dbo.TicketEvents WHERE TicketId = {id} AND ForActivity = 8192;"))
            .ShouldBe([$"[{recorded}]"]);
    }

    /// <summary>In demo mode Edit Attachments answers and does nothing (<c>TicketActivityController.cs:159-163</c>); its form says demo mode.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task Edit_Attachments_in_demo_mode_records_nothing()
    {
        using var client = await SignedInClientAsync(_demoHost!, Admin);
        var id = await TicketIdAsync("Test Ticket C");
        var folder = AttachmentFolder(id);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "notes.txt"), "Some notes.");

        var form = await client.GetFromJsonAsync<TicketActivityFormDto>($"/api/ticket/{id}/activity/ModifyAttachments");
        using var response = await client.PostAsJsonAsync($"/api/ticket/{id}/activity/ModifyAttachments", new TicketActivityValues("x", null, null, false, null, Guid.NewGuid(), "notes.txt"));

        (form!.Activity, form.DisplayName, form.CommentRequired, form.DemoMode).ShouldBe(("ModifyAttachments", "Edit Attachments", false, true));
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        File.Exists(Path.Combine(folder, "notes.txt")).ShouldBeTrue();
        (await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(10), COUNT(*)) FROM dbo.TicketEvents WHERE TicketId = {id} AND ForActivity = 8192;")).ShouldBe(["0"]);
        (await (await SignedInClientAsync(Host, Admin)).GetFromJsonAsync<TicketActivityFormDto>($"/api/ticket/{id}/activity/ModifyAttachments"))!.DemoMode.ShouldBeFalse();
    }

    /// <summary>BR-12: Edit Attachments on a closed ticket is refused before any file is touched (DEV-35).</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task Edit_Attachments_on_a_closed_ticket_is_refused_and_touches_no_file()
    {
        using var client = await SignedInClientAsync(Host, Admin);
        var id = await TicketIdAsync("Test Ticket D");
        await SeedDatabase.ExecuteAsync(api, $"UPDATE dbo.Tickets SET TicketStatus = 3 WHERE TicketId = {id};");
        var folder = AttachmentFolder(id);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "notes.txt"), "Some notes.");
        var tempId = Guid.NewGuid();
        await UploadAsync(client, tempId, "plan.txt", "A plan.");

        using var response = await client.PostAsJsonAsync($"/api/ticket/{id}/activity/ModifyAttachments", new TicketActivityValues("x", null, null, false, null, tempId, "notes.txt"));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        Directory.EnumerateFiles(folder).Select(Path.GetFileName).ShouldBe(["notes.txt"]);
        PendingFiles().ShouldBe([$"plan.txt.{tempId}"]);
    }

    /// <summary>BR-12: the pending user is refused every endpoint of the files, as the original's <c>TdAuthorize</c> of the ticket users refuses it.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task A_pending_user_is_refused_every_file_endpoint()
    {
        using var client = await SignedInClientAsync(Host, Pending);
        var id = await TicketIdAsync("Test Ticket D");
        var folder = AttachmentFolder(id);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "notes.txt"), "Some notes.");
        var tempId = Guid.NewGuid();

        using var upload = await client.PostAsJsonAsync("/api/file/upload", new AttachmentUpload(tempId, "notes.txt", [1]));
        using var delete = await client.PostAsJsonAsync("/api/file/delete", new DeletePendingAttachment(tempId, "notes.txt"));
        using var info = await client.GetAsync($"/api/file/get-attachments-info?id={id}");
        using var download = await client.GetAsync($"/api/file/{id}/notes.txt");

        new[] { upload.StatusCode, delete.StatusCode, info.StatusCode, download.StatusCode }.ShouldAllBe(status => status == HttpStatusCode.Forbidden);
        PendingFiles().ShouldBeEmpty();
    }

    private WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> DemoHost() =>
        api.WithWebHostBuilder(builder => builder.UseSetting("TicketDesk:DemoModeEnabled", "true").UseSetting("TicketDesk:FileStorePath", _fileStore));

    private string AttachmentFolder(int id) =>
        Path.Combine(_fileStore, "ticketdesk-attachments", id.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private List<string> PendingFiles() =>
        Directory.Exists(Pendings) ? [.. Directory.EnumerateFiles(Pendings).Select(file => Path.GetFileName(file)).Order(StringComparer.Ordinal)] : [];

    private static async Task UploadAsync(HttpClient client, Guid tempId, string fileName, string text)
    {
        using var response = await client.PostAsJsonAsync("/api/file/upload", new AttachmentUpload(tempId, fileName, Encoding.UTF8.GetBytes(text)));
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static async Task<TicketDto> GetTicketAsync(HttpClient client, int id)
    {
        using var response = await client.GetAsync($"/api/ticket/{id}");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<TicketDto>())!;
    }

    private async Task<int> ProjectIdAsync() =>
        int.Parse(
            (await SeedDatabase.LinesAsync(api, "SELECT CONVERT(nvarchar(10), ProjectId) FROM dbo.Projects WHERE ProjectName = N'Default';")).Single(),
            System.Globalization.CultureInfo.InvariantCulture);

    private async Task<int> TicketIdAsync(string title) =>
        int.Parse(
            (await SeedDatabase.LinesAsync(api, $"SELECT CONVERT(nvarchar(10), TicketId) FROM dbo.Tickets WHERE Title = N'{title}';")).Single(),
            System.Globalization.CultureInfo.InvariantCulture);

    private static async Task<HttpClient> SignedInClientAsync(WebApplicationFactory<Deskizr.Host.TicketDesk.Api.Program> factory, string userName)
    {
        using var anonymous = factory.CreateClient();
        using var signIn = await anonymous.PostAsJsonAsync("/api/auth/sign-in", new SignIn { UserNameOrEmail = userName, Password = "123456" });
        signIn.EnsureSuccessStatusCode();
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await signIn.Content.ReadFromJsonAsync<SessionDto>())!.Token);
        return client;
    }
}
