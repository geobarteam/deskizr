using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Layout;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.JSInterop;
using NSubstitute;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-015: the attachments on the ticket's page and the new ticket page, rendered with bUnit on the client's real registrations (BR-13), only
/// the API clients and the browser (the dropzone's script, <c>wwwroot/js/ticket-file-uploader.js</c>) faked: the in-process twin of
/// <c>AttachmentParityTests</c> and <c>AttachmentUploadParityTests</c> for what the pages do (<c>Views/Ticket/_TicketFiles.cshtml</c>,
/// <c>Views/TicketActivity/_ModifyAttachments.cshtml</c>, <c>Views/Ticket/New.cshtml:230-247</c>, <c>Scripts/ticketdesk/ticket-file-uploader.js</c>).
/// </summary>
public sealed class TicketDeskAttachmentPageTests : DesignSystemContext
{
    private readonly ITicketApi _api = Substitute.For<ITicketApi>();

    private readonly IFileApi _files = Substitute.For<IFileApi>();

    private readonly BunitJSModuleInterop _uploader;

    public TicketDeskAttachmentPageTests()
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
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
        _uploader = JSInterop.SetupModule("./js/ticket-file-uploader.js");
        _uploader.Mode = JSRuntimeMode.Loose;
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

    /// <summary>In demo mode Edit Attachments shows the notice in place of the upload area, starts no upload area and sends no files.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public void Edit_Attachments_in_demo_mode_shows_the_notice_and_sends_no_files()
    {
        _api.GetActivityFormAsync(4, "ModifyAttachments", Arg.Any<CancellationToken>()).Returns(Form(demoMode: true));
        var cut = OpenEditAttachments();

        cut.WaitForAssertion(() => Texts(cut, "#activityPanel label.control-label").ShouldBe(["Files", "Comment"]));
        Texts(cut, "#activityPanel .alert-warning").ShouldBe(["TicketDesk is running demo mode. Attachment Uploads are disabled. To turn off demo mode, please change the setting in application configuration."]);
        cut.FindAll("#attachmentsDropZone").ShouldBeEmpty();

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(4, "ModifyAttachments", new TicketActivityValues(string.Empty, null, null, false), Arg.Any<CancellationToken>()));
        _uploader.VerifyNotInvoke("start");
    }

    /// <summary>
    /// Edit Attachments starts the upload area with the ticket's files, their addresses the API's; an upload goes to the API under the form's
    /// temporary id; the post sends that id and the attached files removed; the upload area stops with the form.
    /// </summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task Edit_Attachments_starts_the_upload_area_and_sends_its_files()
    {
        _api.GetActivityFormAsync(4, "ModifyAttachments", Arg.Any<CancellationToken>()).Returns(Form(demoMode: false));
        _files.GetAttachmentsInfoAsync(4, Arg.Any<CancellationToken>()).Returns([new AttachmentInfoDto("my notes.txt", 11, true, "text/plain", "/api/file/4/my%20notes.txt")]);
        _uploader.Setup<string>("removed").SetResult("my notes.txt");
        Guid? uploadedUnder = null;
        _files.UploadAsync(Arg.Do<AttachmentUpload>(upload => uploadedUnder = upload.TempId), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var cut = OpenEditAttachments();
        cut.WaitForAssertion(() => Texts(cut, "#attachmentsDropZone .dz-message").ShouldBe(["Drop attachments here, or click to select files."]));
        Texts(cut, "#activityPanel label.control-label").ShouldBe(["Files", "Comment"]);

        cut.WaitForAssertion(() => _uploader.VerifyInvoke("start"));
        var start = _uploader.VerifyInvoke("start");
        start.Arguments[1].ShouldBe(new[] { new AttachmentInfoDto("my notes.txt", 11, true, "text/plain", "https://localhost:7028/api/file/4/my%20notes.txt") });
        start.Arguments[2].ShouldBe("content/images/general-file.png");
        var uploads = ((DotNetObjectReference<AttachmentUploads>)start.Arguments[0]!).Value;
        (await uploads.UploadAsync("plan.txt", Encoding.UTF8.GetBytes("A plan."))).ShouldBeTrue();
        (await uploads.DeleteAsync("plan.txt")).ShouldBeTrue();
        await _files.Received(1).UploadAsync(Arg.Is<AttachmentUpload>(upload => upload.FileName == "plan.txt" && upload.Content.SequenceEqual(Encoding.UTF8.GetBytes("A plan."))), Arg.Any<CancellationToken>());
        await _files.Received(1).DeleteAsync(new DeletePendingAttachment(uploadedUnder!.Value, "plan.txt"), Arg.Any<CancellationToken>());

        cut.Find("#activityPanel form").Submit();

        cut.WaitForAssertion(() => _api.Received(1).PerformActivityAsync(
            4, "ModifyAttachments", new TicketActivityValues(string.Empty, null, null, false, null, uploadedUnder, "my notes.txt"), Arg.Any<CancellationToken>()));
        cut.WaitForAssertion(() => _uploader.VerifyInvoke("stop"));
    }

    /// <summary>An upload or a removal the API refuses is answered false to the upload area, which then marks it failed.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task A_refused_upload_or_removal_answers_false()
    {
        _api.GetActivityFormAsync(4, "ModifyAttachments", Arg.Any<CancellationToken>()).Returns(Form(demoMode: false));
        _files.GetAttachmentsInfoAsync(4, Arg.Any<CancellationToken>()).Returns([]);
        _files.UploadAsync(Arg.Any<AttachmentUpload>(), Arg.Any<CancellationToken>()).Returns(Task.FromException(await RefusedAsync()));
        _files.DeleteAsync(Arg.Any<DeletePendingAttachment>(), Arg.Any<CancellationToken>()).Returns(Task.FromException(await RefusedAsync()));
        var cut = OpenEditAttachments();

        cut.WaitForAssertion(() => _uploader.VerifyInvoke("start"));
        var start = _uploader.VerifyInvoke("start");
        var uploads = ((DotNetObjectReference<AttachmentUploads>)start.Arguments[0]!).Value;

        (await uploads.UploadAsync("plan.txt", [1])).ShouldBeFalse();
        (await uploads.DeleteAsync("plan.txt")).ShouldBeFalse();
    }

    /// <summary>Out of demo mode the new ticket form starts the upload area with no file, and Create sends the temporary id its uploads went under.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task The_new_ticket_form_sends_the_temporary_id_of_its_uploads()
    {
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).Returns(new NewTicketFormDto(true, false, 1, [new(1, "Default")], ["Problem"], ["Software"], null, false, null, "me", null, false));
        JSInterop.SetupModule("./js/ticket-editor.js").Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p>It jams</p>", string.Empty, string.Empty, string.Empty, string.Empty));
        Guid? uploadedUnder = null;
        _files.UploadAsync(Arg.Do<AttachmentUpload>(upload => uploadedUnder = upload.TempId), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        NewTicket? sent = null;
        _api.CreateTicketAsync(Arg.Do<NewTicket>(ticket => sent = ticket), Arg.Any<CancellationToken>()).Returns(new CreatedTicketDto(42));
        var cut = RenderNewTicket();
        cut.WaitForAssertion(() => _uploader.VerifyInvoke("start"));
        var start = _uploader.VerifyInvoke("start");
        start.Arguments[1].ShouldBe(Array.Empty<AttachmentInfoDto>());
        await ((DotNetObjectReference<AttachmentUploads>)start.Arguments[0]!).Value.UploadAsync("notes.txt", [1]);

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

    /// <summary>Leaving the new ticket page stops its upload area.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task Leaving_the_new_ticket_page_stops_its_upload_area()
    {
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).Returns(new NewTicketFormDto(true, false, 1, [new(1, "Default")], ["Problem"], ["Software"], null, false, null, "me", null, false));
        var cut = RenderNewTicket();
        cut.WaitForAssertion(() => _uploader.VerifyInvoke("start"));

        await cut.FindComponent<NewTicketPage>().Instance.DisposeAsync();

        _uploader.VerifyInvoke("stop");
    }

    /// <summary>The demo mode's new ticket form starts no upload area, so leaving it stops none (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public async Task Leaving_the_demo_new_ticket_page_stops_no_upload_area()
    {
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).Returns(new NewTicketFormDto(true, false, 1, [new(1, "Default")], ["Problem"], ["Software"], null, false, null, "me", null, false));
        var first = RenderNewTicket();
        first.WaitForAssertion(() => _uploader.VerifyInvoke("start"));
        await DisposeComponentsAsync();
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).Returns(new NewTicketFormDto(true, false, 1, [new(1, "Default")], ["Problem"], ["Software"], null, false, null, "me", null, true));

        var cut = RenderNewTicket();
        cut.WaitForElement("main form [data-files-notice]");
        await cut.FindComponent<NewTicketPage>().Instance.DisposeAsync();

        _uploader.VerifyInvoke("start", 1);
        _uploader.VerifyInvoke("stop", 1);
    }

    /// <summary>Edit Attachments' upload area stops once with its form; another activity's form then stops none (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-015")]
    public void The_upload_area_stops_once_with_its_form()
    {
        _api.GetActivityFormAsync(4, "ModifyAttachments", Arg.Any<CancellationToken>()).Returns(Form(demoMode: false));
        _api.GetActivityFormAsync(4, "AddComment", Arg.Any<CancellationToken>()).Returns(new TicketActivityFormDto("AddComment", "Comment", true, true, null, null, null));
        _files.GetAttachmentsInfoAsync(4, Arg.Any<CancellationToken>()).Returns([]);
        var cut = OpenEditAttachments();
        cut.WaitForAssertion(() => _uploader.VerifyInvoke("start"));

        cut.Find("#activityButtonsPanel button[data-ticket-activity='AddComment']").Click();
        cut.WaitForAssertion(() => Texts(cut, "#activityPanel button[type=submit]").ShouldBe(["Comment"]));
        cut.Find("#activityPanel .panel-footer a").Click();

        cut.WaitForAssertion(() => cut.FindAll("#activityPanel form").ShouldBeEmpty());
        _uploader.VerifyInvoke("stop", 1);
        _uploader.VerifyInvoke("start", 1);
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
