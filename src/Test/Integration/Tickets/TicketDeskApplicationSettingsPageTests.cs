using System.Net;
using System.Text;
using Bunit;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-019: the application settings page rendered with bUnit on the client's real registrations (BR-13), only the API client and the
/// browser (the select2 script, <c>wwwroot/js/application-settings.js</c>) faked: the in-process twin of <c>ApplicationSettingsParityTests</c>
/// for what the page does (<c>Views/ApplicationSettings/Index.cshtml</c>).
/// </summary>
public sealed class TicketDeskApplicationSettingsPageTests : BunitContext
{
    private static readonly RoleOptionDto[] s_roles = [new("TdPendingUsers", "Pending Approval"), new("TdAdministrators", "Administrator")];

    private readonly IApplicationSettingsApi _api = Substitute.For<IApplicationSettingsApi>();

    private readonly BunitJSModuleInterop _script;

    public TicketDeskApplicationSettingsPageTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        Services.AddFakeAuthApi();
        Services.RemoveAll<IApplicationSettingsApi>();
        Services.AddSingleton(_api);
        JSInterop.Mode = JSRuntimeMode.Loose;
        _script = JSInterop.SetupModule("./js/application-settings.js");
        _api.GetAsync(Arg.Any<CancellationToken>()).Returns(new ApplicationSettingsDto(Stored(), s_roles));
    }

    [Fact]
    [Trait("Item", "P-019")]
    public void The_page_shows_the_stored_settings_and_starts_the_lists_on_them()
    {
        var cut = Render<ApplicationSettingsPage>();

        cut.WaitForAssertion(() => cut.Find("#Permissions_AllowInternalUsersToEditTags").HasAttribute("checked").ShouldBeTrue());
        cut.Find("#Permissions_AllowInternalUsersToEditPriority").HasAttribute("checked").ShouldBeFalse();
        cut.Find("#Permissions_AllowInternalUsersToSetOwner").HasAttribute("checked").ShouldBeFalse();
        cut.Find("#Permissions_AllowInternalUsersToSetAssigned").HasAttribute("checked").ShouldBeTrue();
        cut.Find("#IsSummernote").HasAttribute("checked").ShouldBeFalse();
        cut.Find("#IsPagedown").HasAttribute("checked").ShouldBeTrue();
        cut.FindAll("main h2.panel-title").Select(title => title.TextContent).ShouldBe(["Global permissions", "General settings", "List settings", "Security settings"]);
        cut.FindAll("#SecuritySettings_DefaultLogonDomain").ShouldBeEmpty();
        var start = _script.VerifyInvoke("start");
        start.Arguments[0].ShouldBe(new ApplicationSettingsLists(["Problem"], ["Software", "Network"], ["High"], ["TdPendingUsers"]), new ListsComparer());
        start.Arguments[1].ShouldBe(s_roles);
    }

    [Fact]
    [Trait("Item", "P-019")]
    public async Task A_save_sends_the_form_with_the_lists_and_shows_what_was_saved()
    {
        var saved = Stored() with { AllowInternalUsersToEditPriority = true, DefaultTextEditorType = "summernote", Categories = ["Billing"] };
        _api.UpdateAsync(Arg.Any<ApplicationSettingsForm>(), Arg.Any<CancellationToken>()).Returns(new ApplicationSettingsDto(saved, s_roles));
        _script.Setup<ApplicationSettingsLists>("read").SetResult(new(["Incident"], ["Billing"], [], ["TdPendingUsers", "TdAdministrators"]));
        var cut = Render<ApplicationSettingsPage>();
        cut.WaitForAssertion(() => cut.Find("#IsPagedown").HasAttribute("checked").ShouldBeTrue());

        cut.Find("#Permissions_AllowInternalUsersToEditPriority").Change(true);
        cut.Find("#IsSummernote").Change("summernote");
        cut.Find("form").Submit();

        cut.WaitForAssertion(() => _script.VerifyInvoke("start", 2));
        await _api.Received(1).UpdateAsync(
            Arg.Is<ApplicationSettingsForm>(form => form.AllowInternalUsersToEditPriority && form.AllowInternalUsersToEditTags && !form.AllowInternalUsersToSetOwner
                && form.AllowInternalUsersToSetAssigned && form.DefaultTextEditorType == "summernote" && form.TicketTypes.SequenceEqual(new[] { "Incident" })
                && form.Categories.SequenceEqual(new[] { "Billing" }) && form.Priorities.Length == 0
                && form.DefaultRoles.SequenceEqual(new[] { "TdPendingUsers", "TdAdministrators" })),
            Arg.Any<CancellationToken>());
        cut.Find("#IsSummernote").HasAttribute("checked").ShouldBeTrue();
        cut.Find("#Permissions_AllowInternalUsersToEditPriority").HasAttribute("checked").ShouldBeTrue();
        _script.Invocations["start"][1].Arguments[0].ShouldBe(new ApplicationSettingsLists(["Problem"], ["Billing"], ["High"], ["TdPendingUsers"]), new ListsComparer());
    }

    [Fact]
    [Trait("Item", "P-019")]
    public async Task The_lists_script_is_loaded_once_and_stopped_when_the_page_goes()
    {
        _api.UpdateAsync(Arg.Any<ApplicationSettingsForm>(), Arg.Any<CancellationToken>()).Returns(new ApplicationSettingsDto(Stored(), s_roles));
        _script.Setup<ApplicationSettingsLists>("read").SetResult(new(["Problem"], ["Software"], ["High"], ["TdPendingUsers"]));
        var cut = Render<ApplicationSettingsPage>();
        cut.WaitForAssertion(() => _script.VerifyInvoke("start"));
        cut.Find("form").Submit();
        cut.WaitForAssertion(() => _script.VerifyInvoke("start", 2));

        await DisposeComponentsAsync();

        JSInterop.VerifyInvoke("import", 1);
        _script.VerifyInvoke("stop");
    }

    [Fact]
    [Trait("Item", "P-019")]
    public async Task The_lists_are_read_no_more_once_released()
    {
        var editor = Services.GetRequiredService<IApplicationSettingsEditor>();
        await editor.StartAsync(new([], [], [], []), s_roles);

        await ((IAsyncDisposable)editor).DisposeAsync();

        (await Should.ThrowAsync<InvalidOperationException>(editor.ReadAsync)).Message.ShouldBe("The lists are not started.");
    }

    [Fact]
    [Trait("Item", "P-019")]
    public void Settings_the_api_cannot_give_fail_the_page()
    {
        _api.GetAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));

        Should.Throw<InvalidOperationException>(() => Render<ApplicationSettingsPage>());
    }

    private static ApplicationSettingsForm Stored() => new()
    {
        AllowInternalUsersToEditTags = true,
        AllowInternalUsersToSetAssigned = true,
        DefaultTextEditorType = "pagedown",
        TicketTypes = ["Problem"],
        Categories = ["Software", "Network"],
        Priorities = ["High"],
        DefaultRoles = ["TdPendingUsers"],
    };

    private sealed class ListsComparer : IEqualityComparer<object?>
    {
        public new bool Equals(object? x, object? y) => Text(x) == Text(y);

        public int GetHashCode(object? obj) => Text(obj).GetHashCode(StringComparison.Ordinal);

        private static string Text(object? value) => value is ApplicationSettingsLists lists
            ? string.Join("|", string.Join(",", lists.TicketTypes), string.Join(",", lists.Categories), string.Join(",", lists.Priorities), string.Join(",", lists.DefaultRoles))
            : string.Empty;
    }
}

/// <summary>
/// P-019 on the client's real registrations with its real Refit client, only the network faked: each call goes to its route on the
/// configured address, and its answer is read back.
/// </summary>
public sealed class TicketDeskApplicationSettingsClientTests : BunitContext
{
    private readonly List<(HttpMethod Method, Uri? Uri, string? Body)> _requested = [];

    public TicketDeskApplicationSettingsClientTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Api:BaseAddress"] = "https://localhost:7028/" })
            .Build();
        Services.AddClient(configuration);
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.ConfigureAll<HttpClientFactoryOptions>(options => options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = new RecordingHandler(_requested)));
    }

    [Fact]
    [Trait("Item", "P-019")]
    public async Task Each_call_goes_to_its_route_and_its_answer_is_read()
    {
        var settings = Services.GetRequiredService<IApplicationSettingsServiceDelegate>();

        var page = await settings.GetAsync(CancellationToken.None);
        page.Error.ShouldBeNull();
        page.Value!.Settings.Categories.ShouldBe(["Software"]);
        page.Value.Roles.ShouldBe([new RoleOptionDto("TdPendingUsers", "Pending Approval")]);
        (await settings.UpdateAsync(new ApplicationSettingsForm { DefaultTextEditorType = "pagedown", Categories = ["Billing"] }, CancellationToken.None))
            .Value!.Settings.DefaultTextEditorType.ShouldBe("summernote");

        _requested.ShouldBe([
            (HttpMethod.Get, new Uri("https://localhost:7028/api/admin/application-settings"), null),
            (HttpMethod.Post, new Uri("https://localhost:7028/api/admin/application-settings"),
                """{"allowInternalUsersToEditPriority":false,"allowInternalUsersToEditTags":false,"allowInternalUsersToSetOwner":false,"allowInternalUsersToSetAssigned":false,"defaultTextEditorType":"pagedown","ticketTypes":[],"categories":["Billing"],"priorities":[],"defaultRoles":[]}"""),
        ]);
    }

    private sealed class RecordingHandler(List<(HttpMethod Method, Uri? Uri, string? Body)> requested) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            requested.Add((request.Method, request.RequestUri, body));
            const string Answer = """
                {"settings":{"allowInternalUsersToEditTags":true,"defaultTextEditorType":"summernote","ticketTypes":[],"categories":["Software"],"priorities":[],"defaultRoles":[]},
                 "roles":[{"name":"TdPendingUsers","displayName":"Pending Approval"}]}
                """;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Answer, Encoding.UTF8, "application/json") };
        }
    }
}
