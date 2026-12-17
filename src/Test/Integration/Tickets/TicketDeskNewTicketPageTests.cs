using System.Net;
using System.Text;
using Bunit;
using Bunit.TestDoubles;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using Microsoft.JSInterop;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Refit;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-011: the new ticket page rendered with bUnit on the client's real registrations (BR-13), only the API clients and the browser (the
/// editors' script) faked: the in-process twin of <c>NewTicketParityTests</c> for what the page does (<c>Views/Ticket/New.cshtml</c>,
/// <c>Scripts/ticketdesk/ticket-details.js</c> and <c>ticket-tags.js</c>).
/// </summary>
public sealed class TicketDeskNewTicketPageTests : BunitContext
{
    private const string Module = "./js/ticket-editor.js";

    private readonly ITicketApi _api = Substitute.For<ITicketApi>();

    private readonly BunitJSModuleInterop _editor;

    public TicketDeskNewTicketPageTests()
    {
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<ITicketApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _editor = JSInterop.SetupModule(Module);
        _editor.Mode = JSRuntimeMode.Loose;
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).Returns(Form());
    }

    [Fact]
    [Trait("Item", "P-011")]
    public void The_page_shows_the_fields_the_form_allows_and_starts_the_editors()
    {
        var cut = Render<NewTicketPage>();

        cut.WaitForAssertion(() => cut.Find("main .panel-heading .panel-title").TextContent.ShouldBe("Create new ticket"));
        Texts(cut, "main form .panel-body > .form-group > label, main form .panel-body > .form-group > div > label.checkbox-inline").ShouldBe(
            ["Project", "Title", "Type", "Category", "Priority", "Affects Customer", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Tags", "Details", "Owner", "Assigned To", "Files"]);
        Texts(cut, "#ProjectId option").ShouldBe(["-- select --", "Default", "NullSoft"]);
        cut.FindAll("#ProjectId option").Select(option => option.GetAttribute("value")).ShouldBe([string.Empty, "1", "2"]);
        cut.Find("#Title").GetAttribute("placeholder").ShouldBe("Ticket title");
        Texts(cut, "#TicketType option").ShouldBe(["-- select --", "Problem", "Question"]);
        Texts(cut, "#Category option").ShouldBe(["-- select --", "Software"]);
        Texts(cut, "#Priority option").ShouldBe(["-- select --", "High", "Low"]);
        Texts(cut, "#Owner option").ShouldBe(["Admin User", "HelpDesk User"]);
        cut.Find("#Owner").GetAttribute("value").ShouldBe("staff");
        Texts(cut, "#AssignedTo option").ShouldBe(["-- unassigned --", "Admin User"]);
        cut.FindAll("#ticketTags").Count.ShouldBe(1);
        cut.FindAll("#wmd-input-ticketDetails").Count.ShouldBe(1);
        cut.FindAll("#wmd-button-bar-ticketDetails").ShouldBeEmpty();
        Texts(cut, "main form .alert-warning").ShouldBe(["TicketDesk is running demo mode. Attachment Uploads are disabled. To turn off demo mode, please change the setting in application configuration."]);
        cut.FindAll("#attachmentsDropZone").ShouldBeEmpty();
        Texts(cut, "main button[type=submit]").ShouldBe(["Create"]);
        cut.Find("main .panel-footer a").GetAttribute("href").ShouldBe("/ticket");
        _editor.VerifyInvoke("start").Arguments.Take(2).ShouldBe([true, true]);
    }

    [Fact]
    [Trait("Item", "P-011")]
    public void An_internal_user_with_one_project_and_the_markdown_editor_gets_only_what_is_allowed()
    {
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).Returns(Form() with
        {
            IsHtml = false,
            IsMultiProject = false,
            ProjectId = 1,
            Projects = [new(1, "Default")],
            Priorities = null,
            AllowEditTags = false,
            Owners = null,
            AssignedUsers = null,
            DemoMode = false,
        });

        var cut = Render<NewTicketPage>();

        cut.WaitForAssertion(() => Texts(cut, "main form .panel-body > .form-group > label, main form .panel-body > .form-group > div > label.checkbox-inline").ShouldBe(
            ["Title", "Type", "Category", "Affects Customer", "Due Date", "Target Date", "Resolution Date", "Estimated Duration", "Actual Duration", "Details", "Files"]));
        cut.FindAll("#ProjectId, #Priority, #Owner, #AssignedTo, #ticketTags, main form .alert-warning").ShouldBeEmpty();
        cut.FindAll("#wmd-button-bar-ticketDetails").Count.ShouldBe(1);
        Texts(cut, "main form .nav-tabs a").ShouldBe(["Edit", "Preview"]);
        Texts(cut, "#attachmentsDropZone .dz-message").ShouldBe(["Drop attachments here, or click to select files."]);
        _editor.VerifyInvoke("start").Arguments.Take(2).ShouldBe([false, false]);
    }

    [Fact]
    [Trait("Item", "P-011")]
    public void Create_on_an_empty_form_shows_the_messages_and_sends_nothing()
    {
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues(string.Empty, string.Empty, string.Empty, string.Empty, string.Empty));
        var cut = Render<NewTicketPage>();
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));

        cut.Find("#Title").Change(new string('x', 501));
        cut.Find("#EstimatedDuration").Change("abc");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Texts(cut, "main .validation-message").ShouldBe(
            ["The Project field is required.", "The field Title must be a string with a maximum length of 500.", "The Type field is required.", "The Category field is required.", "The field Estimated Duration must be a number.", "This field is required."]));
        _api.DidNotReceiveWithAnyArgs().CreateTicketAsync(default!, default);
    }

    [Fact]
    [Trait("Item", "P-011")]
    public void Create_sends_the_form_with_the_editors_values_and_opens_the_ticket()
    {
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p>It smokes</p>", "printer,fire", "12/24/2026", string.Empty, "1/2/2027"));
        NewTicket? sent = null;
        _api.CreateTicketAsync(Arg.Do<NewTicket>(ticket => sent = ticket), Arg.Any<CancellationToken>()).Returns(new CreatedTicketDto(42));
        var navigation = Services.GetRequiredService<BunitNavigationManager>();
        var cut = Render<NewTicketPage>();
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));

        cut.Find("#ProjectId").Change("2");
        cut.Find("#Title").Change("Printer on fire");
        cut.Find("#TicketType").Change("Problem");
        cut.Find("#Category").Change("Software");
        cut.Find("#Priority").Change("High");
        cut.Find("#affectsCustomer").Change(true);
        cut.Find("#EstimatedDuration").Change("2");
        cut.Find("#Owner").Change("admin");
        cut.Find("#AssignedTo").Change("admin");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => navigation.Uri.ShouldBe("http://localhost/ticket/42"));
        sent.ShouldBe(new NewTicket
        {
            ProjectId = 2,
            Title = "Printer on fire",
            TicketType = "Problem",
            Category = "Software",
            Priority = "High",
            AffectsCustomer = true,
            DueDate = "12/24/2026",
            TargetDate = string.Empty,
            ResolutionDate = "1/2/2027",
            EstimatedDuration = "2",
            TagList = "printer,fire",
            Details = "<p>It smokes</p>",
            IsHtml = true,
            Owner = "admin",
            AssignedTo = "admin",
        });
    }

    /// <summary>Without the tags, the owner and the assignee on the form, none is sent: the API takes the user as the owner.</summary>
    [Fact]
    [Trait("Item", "P-011")]
    public void What_the_form_does_not_show_is_not_sent()
    {
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).Returns(Form() with { IsMultiProject = false, ProjectId = 1, AllowEditTags = false, Owners = null, AssignedUsers = null, Priorities = null });
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("Stuck", "ignored", string.Empty, string.Empty, string.Empty));
        NewTicket? sent = null;
        _api.CreateTicketAsync(Arg.Do<NewTicket>(ticket => sent = ticket), Arg.Any<CancellationToken>()).Returns(new CreatedTicketDto(7));
        var cut = Render<NewTicketPage>();
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));

        cut.Find("#Title").Change("Mouse");
        cut.Find("#TicketType").Change("Question");
        cut.Find("#Category").Change("Software");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => sent.ShouldNotBeNull());
        (sent!.ProjectId, sent.TagList, sent.Owner, sent.AssignedTo, sent.Priority).ShouldBe((1, (string?)null, (string?)null, (string?)null, (string?)null));
    }

    [Fact]
    [Trait("Item", "P-011")]
    public async Task The_apis_refusal_shows_each_message_at_its_field()
    {
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p><br></p>", string.Empty, string.Empty, string.Empty, string.Empty));
        _api.CreateTicketAsync(Arg.Any<NewTicket>(), Arg.Any<CancellationToken>()).ThrowsAsync(await RefusedAsync());
        var navigation = Services.GetRequiredService<BunitNavigationManager>();
        var cut = Render<NewTicketPage>();
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));
        cut.Find("#ProjectId").Change("1");
        cut.Find("#Title").Change("x");
        cut.Find("#TicketType").Change("Problem");
        cut.Find("#Category").Change("Software");

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Texts(cut, "main .validation-message").ShouldBe(["This field is required."]));
        Texts(cut, "main .alert-danger li").ShouldBe(["Something else."]);
        navigation.Uri.ShouldBe("http://localhost/");
    }

    /// <summary>
    /// A second Create clears the API's earlier messages, the editors are started once whatever the renders, and nobody assigned is the
    /// empty choice (written after the code, for the mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task A_second_create_clears_the_apis_earlier_messages_and_the_editors_start_once()
    {
        _editor.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("<p><br></p>", string.Empty, string.Empty, string.Empty, string.Empty));
        var refusals = new Queue<ApiException>([await RefusedAsync(), await RefusedAsync("""{"":["Something else."]}""")]);
        _api.CreateTicketAsync(Arg.Any<NewTicket>(), Arg.Any<CancellationToken>()).Returns(_ => Task.FromException<CreatedTicketDto>(refusals.Dequeue()));
        var cut = Render<NewTicketPage>();
        cut.WaitForAssertion(() => cut.FindAll("#Title").Count.ShouldBe(1));
        cut.Find("#AssignedTo").GetAttribute("value").ShouldBe(string.Empty);
        cut.Find("#ProjectId").Change("1");
        cut.Find("#Title").Change("x");
        cut.Find("#TicketType").Change("Problem");
        cut.Find("#Category").Change("Software");
        cut.Find("form").Submit();
        cut.WaitForAssertion(() => Texts(cut, "main .validation-message").ShouldBe(["This field is required."]));

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Texts(cut, "main .validation-message").ShouldBeEmpty());
        Texts(cut, "main .alert-danger li").ShouldBe(["Something else."]);
        _editor.VerifyInvoke("start", calledTimes: 1);
    }

    /// <summary>When the page goes, the editors are taken off its elements (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task Leaving_the_page_stops_the_editors()
    {
        var cut = Render<NewTicketPage>();
        cut.WaitForAssertion(() => _editor.VerifyInvoke("start"));

        await DisposeComponentsAsync();

        _editor.VerifyInvoke("stop");
    }

    [Fact]
    [Trait("Item", "P-011")]
    public void A_failure_of_the_api_shows_the_error_page()
    {
        _api.GetNewTicketFormAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));

        Should.Throw<InvalidOperationException>(() => Render<NewTicketPage>());
    }

    private static async Task<ApiException> RefusedAsync(string errors = """{"Details":["This field is required."],"":["Something else."]}""")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost:7028/api/ticket/new");
        using var response = new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            RequestMessage = request,
            Content = new StringContent($$"""{"title":"One or more validation errors occurred.","status":400,"errors":{{errors}}}""", Encoding.UTF8, "application/problem+json"),
        };
        return await ApiException.Create(request, HttpMethod.Post, response, RefitSettings.ForJsonContext(ApiJsonContext.Default));
    }

    private static List<string> Texts(IRenderedComponent<NewTicketPage> cut, string selector) =>
        [.. cut.FindAll(selector).Select(element => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))];

    private static NewTicketFormDto Form() => new(
        IsHtml: true,
        IsMultiProject: true,
        ProjectId: 0,
        Projects: [new(1, "Default"), new(2, "NullSoft")],
        TicketTypes: ["Problem", "Question"],
        Categories: ["Software"],
        Priorities: ["High", "Low"],
        AllowEditTags: true,
        Owners: [new("admin", "Admin User"), new("staff", "HelpDesk User")],
        Owner: "staff",
        AssignedUsers: [new("admin", "Admin User")],
        DemoMode: true);
}

/// <summary>P-011: the new ticket page's calls through the real Refit client, only the network faked: their routes and their JSON.</summary>
public sealed class TicketDeskNewTicketClientTests : BunitContext
{
    private readonly NewTicketNetwork _network = new();

    public TicketDeskNewTicketClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = _network));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    [Trait("Item", "P-011")]
    public async Task The_new_ticket_calls_take_their_routes_and_read_the_answers()
    {
        var tickets = Services.GetRequiredService<ITicketServiceDelegate>();

        var form = await tickets.GetNewTicketFormAsync(CancellationToken.None);
        var created = await tickets.CreateTicketAsync(new NewTicket { Title = "Printer" }, CancellationToken.None);
        var refused = await tickets.CreateTicketAsync(new NewTicket { Title = "refused" }, CancellationToken.None);

        form.Error.ShouldBeNull();
        (form.Value!.ProjectId, form.Value.Owner, form.Value.Owners!.Single().DisplayName, form.Value.Priorities).ShouldBe((3, "u1", "User One", (string[]?)null));
        created.Value!.TicketId.ShouldBe(42);
        created.Errors.ShouldBeEmpty();
        refused.Value.ShouldBeNull();
        refused.Errors.ShouldBe([new KeyValuePair<string, string>("Title", "Too long."), new KeyValuePair<string, string>(string.Empty, "Refused.")]);
        _network.Requests.ShouldBe([
            "GET https://localhost:7028/api/ticket/new",
            """POST https://localhost:7028/api/ticket/new {"projectId":null,"title":"Printer","ticketType":null,"category":null,"priority":null,"affectsCustomer":false,"dueDate":null,"targetDate":null,"resolutionDate":null,"estimatedDuration":null,"actualDuration":null,"tagList":null,"details":null,"isHtml":false,"owner":null,"assignedTo":null}""",
            """POST https://localhost:7028/api/ticket/new {"projectId":null,"title":"refused","ticketType":null,"category":null,"priority":null,"affectsCustomer":false,"dueDate":null,"targetDate":null,"resolutionDate":null,"estimatedDuration":null,"actualDuration":null,"tagList":null,"details":null,"isHtml":false,"owner":null,"assignedTo":null}""",
        ]);
    }

    /// <summary>
    /// A refusal without field messages is one message of the whole form: the problem's title, the status of an answer that is no
    /// problem, or the API out of reach (written after the code, for the mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task A_refusal_without_field_messages_is_one_message_of_the_form()
    {
        var tickets = Services.GetRequiredService<ITicketServiceDelegate>();

        var conflict = await tickets.CreateTicketAsync(new NewTicket { Title = "conflict" }, CancellationToken.None);
        var failed = await tickets.CreateTicketAsync(new NewTicket { Title = "failed" }, CancellationToken.None);
        var down = await tickets.CreateTicketAsync(new NewTicket { Title = "down" }, CancellationToken.None);
        var odd = await tickets.CreateTicketAsync(new NewTicket { Title = "odd" }, CancellationToken.None);

        conflict.Errors.ShouldBe([new KeyValuePair<string, string>(string.Empty, "Taken.")]);
        failed.Errors.ShouldBe([new KeyValuePair<string, string>(string.Empty, "The API answered Internal Server Error.")]);
        down.Errors.ShouldBe([new KeyValuePair<string, string>(string.Empty, "The API could not be reached.")]);
        odd.Errors.ShouldBe([new KeyValuePair<string, string>(string.Empty, "The API answered with an error.")]);
    }

    /// <summary>The network: it answers the routes as the API does, 400 for the title refused, and keeps what was asked.</summary>
    private sealed class NewTicketNetwork : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : " " + await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add($"{request.Method} {request.RequestUri}{body}");
            if (body.Contains("\"down\"", StringComparison.Ordinal))
            {
                throw new HttpRequestException("down");
            }

            if (body.Contains("\"odd\"", StringComparison.Ordinal))
            {
                // A status no standard names has no reason phrase.
                return new HttpResponseMessage((HttpStatusCode)599) { RequestMessage = request, Content = new StringContent("odd", Encoding.UTF8, "text/plain") };
            }

            if (body.Contains("\"conflict\"", StringComparison.Ordinal) || body.Contains("\"failed\"", StringComparison.Ordinal))
            {
                var conflict = body.Contains("\"conflict\"", StringComparison.Ordinal);
                return new HttpResponseMessage(conflict ? HttpStatusCode.Conflict : HttpStatusCode.InternalServerError)
                {
                    RequestMessage = request,
                    ReasonPhrase = conflict ? "Conflict" : "Internal Server Error",
                    Content = conflict
                        ? new StringContent("""{"title":"Taken.","status":409}""", Encoding.UTF8, "application/problem+json")
                        : new StringContent("failed", Encoding.UTF8, "text/plain"),
                };
            }

            var (status, json) = (request.Method.Method, body.Contains("refused", StringComparison.Ordinal)) switch
            {
                ("GET", _) => (HttpStatusCode.OK, """
                    {"isHtml":true,"isMultiProject":true,"projectId":3,"projects":[{"projectId":3,"projectName":"P"}],"ticketTypes":["T"],"categories":["C"],
                     "priorities":null,"allowEditTags":true,"owners":[{"id":"u1","displayName":"User One"}],"owner":"u1","assignedUsers":null,"demoMode":false}
                    """),
                (_, true) => (HttpStatusCode.BadRequest, """{"title":"One or more validation errors occurred.","status":400,"errors":{"Title":["Too long."],"":["Refused."]}}"""),
                _ => (HttpStatusCode.OK, """{"ticketId":42}"""),
            };
            return new HttpResponseMessage(status)
            {
                RequestMessage = request,
                Content = new StringContent(json, Encoding.UTF8, status == HttpStatusCode.OK ? "application/json" : "application/problem+json"),
            };
        }
    }
}

/// <summary>P-011: the editors' script driven through the real <c>TicketEditor</c>, the browser faked: what it starts, reads and asks.</summary>
public sealed class TicketDeskTicketEditorTests : BunitContext
{
    private readonly ITicketsApi _tickets = Substitute.For<ITicketsApi>();

    public TicketDeskTicketEditorTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.RemoveAll<ITicketsApi>();
        Services.AddSingleton(_tickets);
        JSInterop.Mode = JSRuntimeMode.Strict;
    }

    [Fact]
    [Trait("Item", "P-011")]
    public async Task The_editor_starts_the_script_reads_it_and_suggests_the_tags_of_the_api()
    {
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
        var module = JSInterop.SetupModule("./js/ticket-editor.js");
        module.SetupVoid("start", _ => true).SetVoidResult();
        module.Setup<TicketEditorValues>("read").SetResult(new TicketEditorValues("d", "t", "1", "2", "3"));
        module.SetupVoid("stop").SetVoidResult();
        _tickets.GetTagListAsync("pri", Arg.Any<CancellationToken>()).Returns([new TagSuggestionDto("printer", "printer")]);
        var editor = Services.GetRequiredService<ITicketEditor>();

        await editor.StartAsync(isHtml: false, allowTags: true);
        var values = await editor.ReadAsync();
        var start = module.VerifyInvoke("start");
        var suggestions = await ((DotNetObjectReference<TagSuggestions>)start.Arguments[3]!).Value.SuggestTagsAsync("pri");
        await ((IAsyncDisposable)editor).DisposeAsync();

        start.Arguments.Take(3).ShouldBe([false, true, "pt-BR"]);
        values.ShouldBe(new TicketEditorValues("d", "t", "1", "2", "3"));
        suggestions.ShouldBe([new TagSuggestionDto("printer", "printer")]);
        module.VerifyInvoke("stop");
    }

    /// <summary>
    /// A start again keeps the module and the suggestions' reference; a dispose releases the reference; the values are refused before a
    /// start; a tag list that fails suggests nothing (written after the code, for the mutation check).
    /// </summary>
    [Fact]
    [Trait("Item", "P-011")]
    public async Task The_editor_keeps_its_module_releases_it_and_refuses_a_read_before_its_start()
    {
        var module = JSInterop.SetupModule("./js/ticket-editor.js");
        module.SetupVoid("start", _ => true).SetVoidResult();
        module.SetupVoid("stop").SetVoidResult();
        _tickets.GetTagListAsync("pri", Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));
        var editor = Services.GetRequiredService<ITicketEditor>();

        (await Should.ThrowAsync<InvalidOperationException>(editor.ReadAsync)).Message.ShouldBe("The editors are not started.");
        await editor.StopAsync();
        await editor.StartAsync(isHtml: true, allowTags: true);
        await editor.StartAsync(isHtml: true, allowTags: false);
        var starts = module.Invocations["start"];
        var reference = (DotNetObjectReference<TagSuggestions>)starts[0].Arguments[3]!;
        var suggestions = await reference.Value.SuggestTagsAsync("pri");
        await ((IAsyncDisposable)editor).DisposeAsync();

        JSInterop.Invocations["import"].Count.ShouldBe(1);
        starts.Count.ShouldBe(2);
        starts[1].Arguments[3].ShouldBeSameAs(reference);
        suggestions.ShouldBeEmpty();
        Should.Throw<ObjectDisposedException>(() => reference.Value);
        module.VerifyInvoke("stop", calledTimes: 1);
    }
}
