using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-015 out of demo mode, both applications on the demo data with uploads accepted: a new ticket takes the files uploaded
/// to its form and not removed; Edit Attachments removes attached files, adds uploaded ones and records its event; a file attached under
/// a name the ticket already has is numbered (<c>TicketDeskFileStorage.MoveFile</c>). The uploads go through the dropzone of each
/// application, kept through JavaScript interop on the port (DEV-27). Each test removes its tickets, files and events.
/// </summary>
[Collection(UploadParityGroup.Name)]
public sealed class AttachmentUploadParityTests(UploadParityFixture fixture) : IAsyncLifetime
{
    private const string TitlePrefix = "P015 ";

    private ParitySelectors S => fixture.Selectors;

    public Task InitializeAsync() => CleanUpAsync();

    public Task DisposeAsync() => CleanUpAsync();

    [Fact]
    [Trait("Item", "P-015")]
    public async Task A_new_ticket_takes_the_files_uploaded_and_not_removed()
    {
        var page = await AttachmentParity.SignedInPageAsync(fixture, AttachmentParity.Staff);
        await page.GotoAsync("ticket/new");
        await Assertions.Expect(page.Locator(S.NewTicketHtmlEditor)).ToBeVisibleAsync();

        await page.Locator(S.DropzoneInput).SetInputFilesAsync([TextFile("notes.txt", "Some notes."), TextFile("plan.txt", "A plan.")]);

        await Assertions.Expect(page.Locator(S.DropzoneDonePreviews)).ToHaveCountAsync(2);
        await Assertions.Expect(page.Locator(S.DropzonePreviewNames)).ToHaveTextAsync(["notes.txt", "plan.txt"]);
        await Assertions.Expect(page.Locator(S.DropzonePreviewSizes)).ToHaveTextAsync([new Regex(@"^\s*11\s*b\s*$"), new Regex(@"^\s*7\s*b\s*$")]);
        PendingNames().ShouldBe(["notes.txt", "plan.txt"]);

        await page.Locator(S.DropzoneRemoveLinks).Nth(1).ClickAsync();

        await Assertions.Expect(page.Locator(S.DropzonePreviewNames)).ToHaveTextAsync(["notes.txt"]);
        (await PendingNamesOnceSettledAsync(1)).ShouldBe(["notes.txt"]);

        await page.Locator(S.NewTicketProject).SelectOptionAsync(new SelectOptionValue { Label = "Default" });
        await page.Locator(S.NewTicketTitle).FillAsync($"{TitlePrefix}Printer jam");
        await page.Locator(S.NewTicketType).SelectOptionAsync("Problem");
        await page.Locator(S.NewTicketCategory).SelectOptionAsync("Hardware");
        await page.Locator(S.NewTicketHtmlEditor).FillAsync("The printer jams.");
        await page.Locator(S.NewTicketSubmit).ClickAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Regex(@"/ticket/\d+$"));
        var id = await AttachmentParity.TicketIdAsync(fixture, $"{TitlePrefix}Printer jam");
        await Assertions.Expect(page.Locator(S.TicketFileLinks)).ToHaveTextAsync(["notes.txt"]);
        await Assertions.Expect(page.Locator(S.TicketEventTitles)).ToHaveTextAsync(["HelpDesk User created the ticket"]);
        (await File.ReadAllTextAsync(Path.Combine(fixture.AttachmentFolder(id), "notes.txt"))).ShouldBe("Some notes.");
        PendingNames().ShouldBeEmpty();
    }

    /// <summary>
    /// Edit Attachments with an attached file: the file shown in the upload area; removed, and another uploaded, the button moves the new
    /// file in, deletes the removed one and records the event "modified ticket attachments" with the lists of both as its comment
    /// (<c>TicketActivityController.cs:164-207</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task Edit_Attachments_removes_and_adds_files_and_records_both()
    {
        var id = await NewTicketAsync("Swap files");
        var folder = fixture.AttachmentFolder(id);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "notes.txt"), "Some notes.");
        var page = await OpenEditAttachmentsAsync(id);

        await Assertions.Expect(page.Locator(S.ActivityLabels)).ToHaveTextAsync(["Files", "Comment"]);
        await Assertions.Expect(page.Locator(S.DropzonePreviewNames)).ToHaveTextAsync(["notes.txt"]);
        await Assertions.Expect(page.Locator(S.DropzonePreviewSizes)).ToHaveTextAsync([new Regex(@"^\s*11\s*b\s*$")]);

        await page.Locator(S.DropzoneRemoveLinks).ClickAsync();
        await Assertions.Expect(page.Locator(S.DropzonePreviews)).ToHaveCountAsync(0);
        File.Exists(Path.Combine(folder, "notes.txt")).ShouldBeTrue();
        await page.Locator(S.DropzoneInput).SetInputFilesAsync(TextFile("plan.txt", "A plan."));
        await Assertions.Expect(page.Locator(S.DropzoneDonePreviews)).ToHaveCountAsync(1);
        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.TicketFileLinks)).ToHaveTextAsync(["plan.txt"]);
        await Assertions.Expect(page.Locator(S.TicketEventTitles).First).ToHaveTextAsync("Admin User modified ticket attachments");
        Directory.EnumerateFiles(folder).Select(Path.GetFileName).ShouldBe(["plan.txt"]);
        (await LastCommentAsync(id)).ShouldBe(
            "\r\n<dl><dt>\r\nRemoved Files:\r\n</dt>\r\n<dd>    notes.txt</dd>\r\n</dl>\r\n\r\n<dl><dt>\r\nNew files:\r\n</dt>\r\n<dd>    plan.txt</dd>\r\n</dl>\r\n");
    }

    /// <summary>A file uploaded under the name of an attached one is attached as <c>name(1).ext</c>; the event names it as uploaded (<c>TicketDeskFileStorage.cs:58-66</c>).</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task A_file_attached_under_a_name_the_ticket_has_is_numbered()
    {
        var id = await NewTicketAsync("Same name");
        var folder = fixture.AttachmentFolder(id);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "notes.txt"), "Some notes.");
        var page = await OpenEditAttachmentsAsync(id);
        await Assertions.Expect(page.Locator(S.DropzonePreviewNames)).ToHaveTextAsync(["notes.txt"]);

        await page.Locator(S.DropzoneInput).SetInputFilesAsync(TextFile("notes.txt", "Newer notes."));
        await Assertions.Expect(page.Locator(S.DropzoneDonePreviews)).ToHaveCountAsync(1);
        await page.Locator(S.ActivityCommentEditor).FillAsync("Newer notes");
        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.TicketFileLinks)).ToHaveTextAsync(["notes(1).txt", "notes.txt"]);
        (await File.ReadAllTextAsync(Path.Combine(folder, "notes(1).txt"))).ShouldBe("Newer notes.");
        (await LastCommentAsync(id)).ShouldBe("Newer notes\r\n<dl><dt>\r\nNew files:\r\n</dt>\r\n<dd>    notes.txt</dd>\r\n</dl>\r\n");
    }

    private static FilePayload TextFile(string name, string text) =>
        new() { Name = name, MimeType = "text/plain", Buffer = Encoding.UTF8.GetBytes(text) };

    /// <summary>The names of the pending files, without their temporary id.</summary>
    private List<string> PendingNames() =>
        Directory.Exists(fixture.PendingFolder())
            ? [.. Directory.EnumerateFiles(fixture.PendingFolder()).Select(file => Path.GetFileNameWithoutExtension(file)!).Order(StringComparer.Ordinal)]
            : [];

    /// <summary>The pending files' names once their count is <paramref name="count"/>, or after ten seconds: the delete is the browser's own request, answered after the preview goes.</summary>
    private async Task<List<string>> PendingNamesOnceSettledAsync(int count)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (PendingNames().Count != count && DateTime.UtcNow < deadline)
        {
            await Task.Delay(100);
        }

        return PendingNames();
    }

    private async Task<IPage> OpenEditAttachmentsAsync(int id)
    {
        var page = await AttachmentParity.SignedInPageAsync(fixture, AttachmentParity.Admin);
        await page.GotoAsync($"ticket/{id}");
        await page.Locator(S.TicketActivityButtons).Filter(new() { HasText = "Edit Attachments" }).ClickAsync();
        await Assertions.Expect(page.Locator(S.ActivityCommentEditor)).ToBeVisibleAsync();
        return page;
    }

    /// <summary>A copy of the open demo ticket "Test Ticket B", by the same SQL on both, under the item's title prefix.</summary>
    private async Task<int> NewTicketAsync(string title)
    {
        const string columns = "TicketType, Category, Details, IsHtml, TagList, CreatedBy, CreatedDate, Owner, AssignedTo, TicketStatus, CurrentStatusDate, CurrentStatusSetBy, LastUpdateBy, LastUpdateDate, Priority, AffectsCustomer, ProjectId, DueDate, EstimatedDuration, ActualDuration, TargetDate, ResolutionDate";
        await AttachmentParity.ExecuteAsync(fixture, $"INSERT INTO dbo.Tickets (Title, {columns}) SELECT N'{TitlePrefix}{title}', {columns} FROM dbo.Tickets WHERE Title = N'Test Ticket B';");
        return await AttachmentParity.TicketIdAsync(fixture, $"{TitlePrefix}{title}");
    }

    private async Task<string?> LastCommentAsync(int id)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT TOP 1 Comment FROM dbo.TicketEvents WHERE TicketId = @id AND EventDescription = N'modified ticket attachments' ORDER BY EventId DESC;";
        command.Parameters.AddWithValue("@id", id);
        return (await command.ExecuteScalarAsync()) as string;
    }

    private async Task CleanUpAsync()
    {
        await using (var connection = new SqlConnection(fixture.DatabaseConnectionString))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"SELECT TicketId FROM dbo.Tickets WHERE Title LIKE N'{TitlePrefix}%';";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var folder = fixture.AttachmentFolder(reader.GetInt32(0));
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
        }

        if (Directory.Exists(fixture.PendingFolder()))
        {
            foreach (var file in Directory.EnumerateFiles(fixture.PendingFolder()))
            {
                File.Delete(file);
            }
        }

        await AttachmentParity.ExecuteAsync(
            fixture,
            $"""
            DELETE n FROM dbo.TicketEventNotifications n JOIN dbo.Tickets t ON t.TicketId = n.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
            DELETE s FROM dbo.TicketSubscribers s JOIN dbo.Tickets t ON t.TicketId = s.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
            DELETE e FROM dbo.TicketEvents e JOIN dbo.Tickets t ON t.TicketId = e.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
            DELETE g FROM dbo.TicketTags g JOIN dbo.Tickets t ON t.TicketId = g.TicketId WHERE t.Title LIKE N'{TitlePrefix}%';
            DELETE FROM dbo.Tickets WHERE Title LIKE N'{TitlePrefix}%';
            """);
    }
}
