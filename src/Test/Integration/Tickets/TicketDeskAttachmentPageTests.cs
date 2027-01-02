using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Layout;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-015 and slice 11 of the spec DesignSystem: the attachments on the ticket's page and the new ticket page, rendered with bUnit on the client's
/// real registrations (BR-13), only the API clients and the browser faked: the in-process twin of
/// <c>AttachmentParityTests</c> and <c>AttachmentUploadParityTests</c> for what the pages do (<c>Views/Ticket/_TicketFiles.cshtml</c>,
/// <c>Views/TicketActivity/_ModifyAttachments.cshtml</c>, <c>Views/Ticket/New.cshtml:230-247</c>, <c>Scripts/ticketdesk/ticket-file-uploader.js</c>).
/// </summary>
public sealed class TicketDeskAttachmentPageTests : DesignSystemContext
{
    private readonly ITicketApi _api = Substitute.For<ITicketApi>();

    private readonly IFileApi _files = Substitute.For<IFileApi>();

    private const string Area = "[data-files]";

    /// <summary>The names of the activity's fields: a heading for the files, which are no field of their own, and the comment's label.</summary>
    private const string Labels = "#activityPanel [data-activity-form] label:not([data-files] label), #activityPanel [data-activity-form] [data-group-label]";

    private const string FileRows = "[data-files] li";

    public TicketDeskAttachmentPageTests()
    {
        UseCulture("en-US");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        AddFakeSetupApi(ReadyDatabase);
        AddFakeProjectMenuApi();
        Services.RemoveAll<ITicketApi>();
        Services.AddSingleton(_api);
        Services.RemoveAll<IFileApi>();
        Services.AddSingleton(_files);
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./js/ticket-editor.js").Mode = JSRuntimeMode.Loose;
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket(["my notes.txt", "plan.txt"]));
    }

    /// <summary>Each attached file links to its download from the API, called with the session (DEV-27).</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public void The_files_link_to_their_download_from_the_api()
    {
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));

        cut.WaitForAssertion(() => cut.FindAll("#attachmentsPanel li a").Select(link => link.GetAttribute("href")).ShouldBe(
            ["https://localhost:7028/api/file/4/my%20notes.txt", "https://localhost:7028/api/file/4/plan.txt"]));
    }

    /// <summary>In demo mode Edit Attachments shows the notice in place of the upload area and sends no files.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public void Edit_Attachments_in_demo_mode_shows_the_notice_and_sends_no_files()
    {
        _api.GetActivityFormAsync(4, "ModifyAttachments", Arg.Any<CancellationToken>()).Returns(Form(demoMode: true));
        var cut = OpenEditAttachments();

        cut.WaitForAssertion(() => Texts(cut, Labels).ShouldBe(["Files", "Comment"]));
        Texts(cut, "#activityPanel [data-files-notice]").ShouldBe(["TicketDesk is running demo mode. Attachment Uploads are disabled. To turn off demo mode, please change the setting in application configuration."]);
        cut.FindAll(Area).ShouldBeEmpty();

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(4, "ModifyAttachments", new TicketActivityValues(string.Empty, null, null, false), Arg.Any<CancellationToken>()));
    }

    /// <summary>
    /// Edit Attachments shows the ticket's files with their name, size and state; a file added goes to the API at once under the form's temporary
    /// id, one removed is deleted there, an attached one removed is only taken away; the post sends that id and the attached files removed.
    /// </summary>
    [Fact]
    [Trait("Item", "P-015")]
    [Trait("AC", "AC-18")]
    public void Edit_Attachments_adds_shows_and_removes_files_and_sends_them()
    {
        _api.GetActivityFormAsync(4, "ModifyAttachments", Arg.Any<CancellationToken>()).Returns(Form(demoMode: false));
        _files.GetAttachmentsInfoAsync(4, Arg.Any<CancellationToken>()).Returns(
            [new AttachmentInfoDto("my notes.txt", 11, true, "text/plain", "/api/file/4/my%20notes.txt"), new AttachmentInfoDto("photo.png", 1234567, true, "image/png", "/api/file/4/photo.png")]);
        var uploaded = new List<AttachmentUpload>();
        _files.UploadAsync(Arg.Do<AttachmentUpload>(uploaded.Add), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var cut = OpenEditAttachments();
        cut.WaitForAssertion(() => Texts(cut, FileRows).ShouldBe(["my notes.txt 11 b Attached", "photo.png 1.2 MB Attached"]));
        Texts(cut, Labels).ShouldBe(["Files", "Comment"]);
        Texts(cut, $"{Area} [data-file-choose]").ShouldBe(["Drop attachments here, or click to select files."]);
        cut.FindAll($"{FileRows} img").Select(picture => picture.GetAttribute("src")).ShouldBe(["https://localhost:7028/api/file/4/photo.png"]);

        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("A plan.", "plan.txt"), InputFileContent.CreateFromText("A list.", "list.txt"));

        cut.WaitForAssertion(() => Texts(cut, FileRows).ShouldBe(["my notes.txt 11 b Attached", "photo.png 1.2 MB Attached", "plan.txt 7 b Uploaded", "list.txt 7 b Uploaded"]));
        uploaded.Select(upload => $"{upload.FileName}: {Encoding.UTF8.GetString(upload.Content)}").ShouldBe(["plan.txt: A plan.", "list.txt: A list."]);
        var tempId = uploaded.Select(upload => upload.TempId).Distinct().ShouldHaveSingleItem();

        cut.Find($"{FileRows} button[aria-label='Remove list.txt']").Click();
        cut.Find($"{FileRows} button[aria-label='Remove my notes.txt']").Click();

        cut.WaitForAssertion(() => Texts(cut, FileRows).ShouldBe(["photo.png 1.2 MB Attached", "plan.txt 7 b Uploaded"]));
        _files.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(IFileApi.DeleteAsync)).ShouldBe(1);
        _files.Received(1).DeleteAsync(new DeletePendingAttachment(tempId, "list.txt"), Arg.Any<CancellationToken>());

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(
            4, "ModifyAttachments", new TicketActivityValues(string.Empty, null, null, false, null, tempId, "my notes.txt"), Arg.Any<CancellationToken>()));
    }

    /// <summary>A file the API refuses says so, in the chosen language, and can be taken away although the API refuses that too.</summary>
    [Theory]
    [Trait("Item", "P-015")]
    [Trait("AC", "AC-18")]
    [Trait("AC", "AC-6")]
    [InlineData("en-US", "plan.txt 7 b The file was not uploaded.", "Remove plan.txt")]
    [InlineData("de-DE", "plan.txt 7 b Die Datei wurde nicht hochgeladen.", "plan.txt entfernen")]
    [InlineData("pt-BR", "plan.txt 7 b O arquivo não foi enviado.", "Remover plan.txt")]
    public async Task A_refused_file_says_so_and_can_be_taken_away(string culture, string shown, string remove)
    {
        UseCulture(culture);
        _api.GetActivityFormAsync(4, "ModifyAttachments", Arg.Any<CancellationToken>()).Returns(Form(demoMode: false));
        _files.GetAttachmentsInfoAsync(4, Arg.Any<CancellationToken>()).Returns([]);
        _files.UploadAsync(Arg.Any<AttachmentUpload>(), Arg.Any<CancellationToken>()).Returns(Task.FromException(await RefusedAsync()));
        _files.DeleteAsync(Arg.Any<DeletePendingAttachment>(), Arg.Any<CancellationToken>()).Returns(Task.FromException(await RefusedAsync()));
        var cut = OpenEditAttachments();
        cut.FindAll($"{Area} [data-file-choose]").Count.ShouldBe(1);

        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("A plan.", "plan.txt"));

        cut.WaitForAssertion(() => Texts(cut, FileRows).ShouldBe([shown]));

        cut.Find($"{FileRows} button[aria-label='{remove}']").Click();

        cut.WaitForAssertion(() => cut.FindAll(FileRows).ShouldBeEmpty());
    }

    /// <summary>While a file is on its way it says so and cannot be removed yet; an uploaded one the API does not let go of stays.</summary>
    [Fact]
    [Trait("AC", "AC-18")]
    public async Task A_file_on_its_way_says_so_and_one_the_api_keeps_stays()
    {
        _api.GetActivityFormAsync(4, "ModifyAttachments", Arg.Any<CancellationToken>()).Returns(Form(demoMode: false));
        _files.GetAttachmentsInfoAsync(4, Arg.Any<CancellationToken>()).Returns([]);
        var answer = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _files.UploadAsync(Arg.Any<AttachmentUpload>(), Arg.Any<CancellationToken>()).Returns(answer.Task);
        _files.DeleteAsync(Arg.Any<DeletePendingAttachment>(), Arg.Any<CancellationToken>()).Returns(Task.FromException(await RefusedAsync()));
        var cut = OpenEditAttachments();
        cut.FindAll($"{Area} [data-file-choose]").Count.ShouldBe(1);

        // bUnit gives the file and waits until the page is done with it, which here is after the answer.
        var input = cut.FindComponent<InputFile>();
        var adding = Task.Run(() => input.UploadFiles(InputFileContent.CreateFromText("A plan.", "plan.txt")));
        cut.WaitForAssertion(() => Texts(cut, FileRows).ShouldBe(["plan.txt 7 b Uploading"]));
        cut.Find($"{FileRows} button").HasAttribute("disabled").ShouldBeTrue();
        answer.SetResult();
        await adding;
        cut.WaitForAssertion(() => Texts(cut, FileRows).ShouldBe(["plan.txt 7 b Uploaded"]));
        await cut.Find($"{FileRows} button").ClickAsync();

        Texts(cut, FileRows).ShouldBe(["plan.txt 7 b Uploaded"]);
    }

    /// <summary>A form opened again begins anew: what was removed and not sent is there again, what was added is not, and the post removes nothing.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    [Trait("AC", "AC-18")]
    public void Edit_Attachments_opened_again_after_Cancel_begins_anew()
    {
        _api.GetActivityFormAsync(4, "ModifyAttachments", Arg.Any<CancellationToken>()).Returns(Form(demoMode: false));
        _files.GetAttachmentsInfoAsync(4, Arg.Any<CancellationToken>()).Returns([new AttachmentInfoDto("notes.txt", 11, true, "text/plain", "/api/file/4/notes.txt")]);
        var tempIds = new List<Guid?>();
        _files.UploadAsync(Arg.Do<AttachmentUpload>(upload => tempIds.Add(upload.TempId)), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        _api.PerformActivityAsync(4, "ModifyAttachments", Arg.Do<TicketActivityValues>(values => tempIds.Add(values.DeleteFiles is null ? values.TempId : null)), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var cut = OpenEditAttachments();
        cut.WaitForAssertion(() => Texts(cut, FileRows).ShouldBe(["notes.txt 11 b Attached"]));
        cut.Find($"{FileRows} button").Click();
        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("A plan.", "plan.txt"));
        cut.WaitForAssertion(() => Texts(cut, FileRows).ShouldBe(["plan.txt 7 b Uploaded"]));

        cut.Find("#activityPanel [data-activity-cancel]").Click();
        cut.WaitForAssertion(() => cut.FindAll("#activityPanel form").ShouldBeEmpty());
        cut.Find("#activityButtonsPanel button[data-ticket-activity='ModifyAttachments']").Click();

        cut.WaitForAssertion(() => Texts(cut, FileRows).ShouldBe(["notes.txt 11 b Attached"]));
        cut.Find("#activityPanel form").Submit();
        cut.WaitForAssertion(() => tempIds.Count.ShouldBe(2));
        tempIds[1].ShouldNotBeNull();
        tempIds[1].ShouldNotBe(tempIds[0]);
    }

    /// <summary>Out of demo mode the new ticket form takes files before its editors stand, and Create sends the temporary id they went under.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    [Trait("AC", "AC-18")]
    public async Task The_new_ticket_form_sends_the_temporary_id_of_its_uploads()
    {
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).Returns(new NewTicketFormDto(true, false, 1, [new(1, "Default")], ["Problem"], ["Software"], null, false, null, "me", null, false));
        var editor = JSInterop.SetupModule("./js/ticket-editor.js");
        var started = editor.SetupVoid("start", _ => true);
        editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p>It jams</p>", string.Empty, string.Empty, string.Empty, string.Empty));
        Guid? uploadedUnder = null;
        _files.UploadAsync(Arg.Do<AttachmentUpload>(upload => uploadedUnder = upload.TempId), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        NewTicket? sent = null;
        _api.CreateTicketAsync(Arg.Do<NewTicket>(ticket => sent = ticket), Arg.Any<CancellationToken>()).Returns(new CreatedTicketDto(42));
        var cut = RenderNewTicket();
        cut.WaitForAssertion(() => cut.FindAll($"main {Area} [data-file-choose]").Count.ShouldBe(1));

        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("Some notes.", "notes.txt"));
        cut.WaitForAssertion(() => Texts(cut, $"main {FileRows}").ShouldBe(["notes.txt 11 b Uploaded"]));
        started.SetVoidResult();
        cut.Find("#Title").Change("Printer jam");
        cut.Choose("#TicketType", "Problem");
        cut.Choose("#Category", "Software");
        cut.Find("main form").Submit();

        cut.WaitForAssertion(() => sent.ShouldNotBeNull());
        sent!.TempId.ShouldBe(uploadedUnder);
        uploadedUnder.ShouldNotBeNull();
        await _files.DidNotReceiveWithAnyArgs().GetAttachmentsInfoAsync(default, default);
    }

    /// <summary>The new ticket page in the application's frame, which holds the lists' choices.</summary>
    private IRenderedComponent<AppFrame> RenderNewTicket() =>
        RenderInLayout(builder =>
        {
            builder.OpenComponent<NewTicketPage>(0);
            builder.CloseComponent();
        });

    /// <summary>A new ticket left takes its files with it.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    [Trait("AC", "AC-18")]
    public async Task A_new_ticket_left_keeps_no_files()
    {
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).Returns(new NewTicketFormDto(true, false, 1, [new(1, "Default")], ["Problem"], ["Software"], null, false, null, "me", null, false));
        var cut = RenderNewTicket();
        cut.WaitForAssertion(() => cut.FindAll($"main {Area} [data-file-choose]").Count.ShouldBe(1));
        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("Some notes.", "notes.txt"));
        cut.WaitForAssertion(() => cut.FindAll($"main {FileRows}").Count.ShouldBe(1));

        await cut.FindComponent<NewTicketPage>().Instance.DisposeAsync();

        Services.GetRequiredService<IAttachmentUploader>().Files.ShouldBeEmpty();
    }

    private static void UseCulture(string culture)
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
    }

    private IRenderedComponent<TicketPage> OpenEditAttachments()
    {
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForElement("#activityButtonsPanel button[data-ticket-activity='ModifyAttachments']").Click();
        cut.WaitForElement("#activityPanel form");
        return cut;
    }

    private static TicketActivityFormDto Form(bool demoMode) =>
        new("ModifyAttachments", "Edit Attachments", false, true, null, null, null, null, demoMode);

    private static async Task<Refit.ApiException> RefusedAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:7028/api/file/upload");
        using var response = new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request };
        return await Refit.ApiException.Create(request, HttpMethod.Post, response, new Refit.RefitSettings());
    }

    private static List<string> Texts<TComponent>(IRenderedComponent<TComponent> cut, string selector)
        where TComponent : Microsoft.AspNetCore.Components.IComponent =>
        [.. cut.FindAll(selector).Select(element => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))];

    private static TicketDto Ticket(string[] fileNames) => new(
        TicketId: 4,
        Title: "Fourth ticket",
        TicketStatus: "Active",
        TicketStatusName: "Active",
        ProjectName: "Default",
        Tags: [],
        Priority: "Low",
        Category: "Software",
        TicketType: "Problem",
        AssignedToName: null,
        OwnerName: "Regular User",
        LastUpdateByName: "HelpDesk User",
        LastUpdateDate: new DateTimeOffset(2026, 12, 24, 9, 30, 0, TimeSpan.FromHours(1)),
        CurrentStatusSetByName: "HelpDesk User",
        CurrentStatusDate: new DateTimeOffset(2026, 12, 23, 8, 0, 0, TimeSpan.FromHours(1)),
        CreatedByName: "Regular User",
        CreatedDate: new DateTimeOffset(2026, 12, 20, 19, 5, 0, TimeSpan.FromHours(1)),
        DueDate: null,
        TargetDate: null,
        ResolutionDate: null,
        EstimatedDuration: null,
        ActualDuration: null,
        DetailsHtml: "<p>Details</p>",
        Subscribers: [],
        IsSubscribed: false,
        Activities: [new("AddComment", "Comment"), new("ModifyAttachments", "Edit Attachments")],
        Events: [],
        Files: fileNames);
}
