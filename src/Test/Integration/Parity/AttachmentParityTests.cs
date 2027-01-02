using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-015 in demo mode, the parity tests' first state: the download of an attached file, the attachment info, a path out of
/// the store refused, and uploads refused. Original: <c>TicketDesk.Web.Client/Controllers/FileController.cs</c>,
/// <c>TicketDesk.IO/FileStorage/TicketDeskFileStorage.cs</c>, <c>Controllers/TicketActivityController.cs:154-208</c>,
/// <c>Views/TicketActivity/_ModifyAttachments.cshtml</c>. The port's file endpoints are the API's under <c>/api/file/</c>, called with
/// the session (DEV-27); its upload is a JSON request (DEV-7). Each test removes the files it wrote and the events it caused.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class AttachmentParityTests(ParityFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => fixture.ClosePagesAsync();

    private ParitySelectors S => fixture.Selectors;

    [Fact]
    [Trait("Item", "P-015")]
    public async Task An_attached_file_downloads_with_its_name_and_content()
    {
        var id = await AttachmentParity.TicketIdAsync(fixture, "Test Ticket D");
        var folder = fixture.AttachmentFolder(id);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "notes.txt"), "Some notes.");
        try
        {
            var page = await AttachmentParity.SignedInPageAsync(fixture, AttachmentParity.Staff);
            await page.GotoAsync($"ticket/{id}");

            var download = await page.RunAndWaitForDownloadAsync(() => page.Locator(S.TicketFileLinks).ClickAsync());

            download.SuggestedFilename.ShouldBe("notes.txt");
            (await File.ReadAllTextAsync(await download.PathAsync())).ShouldBe("Some notes.");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>The attachment info of a ticket (<c>FileController.GetAttachmentsInfo</c> with an id): each file's name, size, type and its download address.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task The_attachment_info_lists_a_tickets_files()
    {
        var id = await AttachmentParity.TicketIdAsync(fixture, "Test Ticket D");
        var folder = fixture.AttachmentFolder(id);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "notes.txt"), "Some notes.");
        await File.WriteAllBytesAsync(Path.Combine(folder, "photo.png"), [1, 2, 3, 4]);
        try
        {
            var page = await AttachmentParity.SignedInPageAsync(fixture, AttachmentParity.Staff);

            var response = await page.Context.APIRequest.GetAsync(fixture.FileEndpoint($"get-attachments-info?id={id}").ToString());

            response.Status.ShouldBe(200);
            using var json = JsonDocument.Parse(await response.TextAsync());
            json.RootElement.EnumerateArray()
                .Select(file => $"{file.GetProperty("name").GetString()} {file.GetProperty("size").GetInt64()} {file.GetProperty("isAttached").GetBoolean()} {file.GetProperty("type").GetString()}")
                .Order(StringComparer.Ordinal)
                .ShouldBe(["notes.txt 11 True text/plain", "photo.png 4 True image/png"]);
            json.RootElement.EnumerateArray().Select(file => file.GetProperty("url").GetString()!).Order(StringComparer.Ordinal)
                .ShouldBe([fixture.FileEndpoint($"{id}/notes.txt").AbsolutePath, fixture.FileEndpoint($"{id}/photo.png").AbsolutePath]);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// DEV-35: a file name that climbs out of the ticket's folder (<c>..\</c>) into another ticket's. The original serves the other
    /// file (<c>TicketDeskFileStorage.GetFilePath</c> combines the name as it comes); the port refuses every name that is not a plain
    /// file name, so its answer is no success and carries no byte of the other ticket's file.
    /// </summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task DEV35_a_file_path_out_of_the_tickets_folder()
    {
        var id = await AttachmentParity.TicketIdAsync(fixture, "Test Ticket D");
        var other = await AttachmentParity.TicketIdAsync(fixture, "Test Ticket C");
        var folder = fixture.AttachmentFolder(other);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, "secret.txt"), "Other ticket's secret.");
        try
        {
            var page = await AttachmentParity.SignedInPageAsync(fixture, AttachmentParity.Staff);

            var response = await page.Context.APIRequest.GetAsync(fixture.FileEndpoint($"{id}/..%5C{other}%5Csecret.txt").ToString());

            var served = fixture.Application == ParityApplication.Original;
            response.Ok.ShouldBe(served);
            (await response.TextAsync()).Contains("Other ticket's secret.", StringComparison.Ordinal).ShouldBe(served);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// Edit Attachments in demo mode: the notice in place of the upload area, and its button closes the form with nothing recorded
    /// (<c>TicketActivityController.cs:159-163</c>, <c>_ModifyAttachments.cshtml:23-30</c>).
    /// </summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task Edit_Attachments_in_demo_mode_shows_the_notice_and_records_nothing()
    {
        var id = await AttachmentParity.TicketIdAsync(fixture, "Test Ticket D");
        var events = await AttachmentParity.EventCountAsync(fixture, id);
        var page = await AttachmentParity.SignedInPageAsync(fixture, AttachmentParity.Admin);
        await page.GotoAsync($"ticket/{id}");

        await page.Locator(S.TicketActivityButtons).Filter(new() { HasText = "Edit Attachments" }).ClickAsync();

        await Assertions.Expect(page.Locator(S.ActivityLabels)).ToHaveTextAsync(["Files", "Comment"]);
        await Assertions.Expect(page.Locator(S.ActivityFilesAlert)).ToHaveTextAsync(
            new Regex(@"^\s*TicketDesk is running demo mode\. Attachment Uploads are disabled\.\s+To turn off demo mode, please change the setting in application configuration\.\s*$"));
        await Assertions.Expect(page.Locator(S.ActivityCommentEditor)).ToBeVisibleAsync();

        await page.Locator(S.ActivitySubmit).ClickAsync();

        await Assertions.Expect(page.Locator(S.ActivitySubmit)).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator(S.TicketActivityButtons).Filter(new() { HasText = "Edit Attachments" })).ToBeVisibleAsync();
        (await AttachmentParity.EventCountAsync(fixture, id)).ShouldBe(events);
    }

    /// <summary>
    /// An upload in demo mode is answered and stores nothing (<c>FileController.cs:34-38</c>). The request is each application's own: the
    /// original's form post, the port's JSON request (DEV-7); the outcome is the same.
    /// </summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task An_upload_in_demo_mode_stores_nothing()
    {
        var tempId = Guid.NewGuid().ToString();
        var page = await AttachmentParity.SignedInPageAsync(fixture, AttachmentParity.Staff);

        var response = fixture.Application == ParityApplication.Original
            ? await page.Context.APIRequest.PostAsync(fixture.FileEndpoint($"upload?tempId={tempId}").ToString(), new()
            {
                Multipart = page.Context.APIRequest.CreateFormData().Append("file", new FilePayload { Name = "notes.txt", MimeType = "text/plain", Buffer = Encoding.UTF8.GetBytes("Some notes.") }),
            })
            : await page.Context.APIRequest.PostAsync(fixture.FileEndpoint("upload").ToString(), new()
            {
                DataObject = new { tempId, fileName = "notes.txt", content = Convert.ToBase64String(Encoding.UTF8.GetBytes("Some notes.")) },
            });

        response.Ok.ShouldBeTrue();
        (Directory.Exists(fixture.PendingFolder()) ? Directory.EnumerateFiles(fixture.PendingFolder(), $"*.{tempId}") : []).ShouldBeEmpty();
    }
}
