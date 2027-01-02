using System.Net;
using Bunit;
using Bunit.TestDoubles;
using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client;
using Deskizr.Host.TicketDesk.Client.Shared;
using Deskizr.Host.TicketDesk.Client.Tickets.Pages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Refit;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// P-010: a ticket's page rendered with bUnit on the client's real registrations (BR-13), only the API clients and the browser faked: the
/// in-process twin of <c>TicketViewParityTests</c> for what the page does (<c>Views/Ticket/Index.cshtml</c> and its partials,
/// <c>Scripts/ticketdesk/edit-ticket.js</c>). Since slice 8 of spec DesignSystem on the design system's parts (DEV-55).
/// </summary>
public sealed class TicketDeskTicketPageTests : DesignSystemContext
{
    private readonly ITicketApi _api = Substitute.For<ITicketApi>();

    public TicketDeskTicketPageTests()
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
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket());
    }

    [Fact]
    [Trait("Item", "P-010")]
    [Trait("AC", "AC-14")]
    public void The_page_shows_the_details_the_activity_buttons_the_history_and_the_way_back()
    {
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));

        cut.WaitForAssertion(() => Texts(cut, "[data-ticket-status], [data-ticket-number], [data-dv=page-header] h1").ShouldBe(["More Info", "#4", "Fourth ticket"]));
        Texts(cut, "[data-ticket-project]").ShouldBe(["NullSoft"]);
        Texts(cut, "[data-ticket-tags] li").ShouldBe(["test", "moretest"]);
        Texts(cut, "[data-ticket-summary] > div").ShouldBe(
            ["High Priority Software Problem", "Assigned To: Unassigned", "Owned By: Regular User", "Updated by HelpDesk User at 12/24/2026 9:30 AM"]);
        cut.Find("[data-unassigned]").TextContent.Trim().ShouldBe("Unassigned");
        cut.Find("#detailsText").InnerHtml.Trim().ShouldBe("<p>Some <strong>details</strong></p>");
        Texts(cut, "[data-ticket-panel] dt").ShouldBe(
            ["Status", "Due Date", "Target Date", "Resolution Date", "Updated By", "Updated Date", "Status By", "Status Date", "Created By", "Created Date", "Estimated Duration", "Actual Duration", "Subscribers"]);
        Texts(cut, "[data-ticket-panel] dd").ShouldBe(
            ["More Info", "1/2/2027", "12/31/2026", "", "HelpDesk User", "12/24/2026 9:30 AM", "Admin User", "12/23/2026 8:00 AM", "Regular User", "12/20/2026 7:05 PM", "1.50", "2.25", "Admin UserHelpDesk User"]);
        Texts(cut, "[data-ticket-panel] div:last-child > dd > div").ShouldBe(["Admin User", "HelpDesk User"]);
        Texts(cut, "#watch").ShouldBe(["Unwatch"]);
        cut.Find("#watch").GetAttribute("title").ShouldBe("Unwatch Ticket");
        Texts(cut, "#activityButtonsPanel button").ShouldBe(["Provide Info", "Edit Attachments"]);
        cut.FindAll("#activityButtonsPanel button").Select(button => button.GetAttribute("data-ticket-activity")).ShouldBe(["SupplyMoreInfo", "ModifyAttachments"]);
        cut.FindAll("#attachmentsPanel h2").ShouldBeEmpty();
        Texts(cut, "[data-ticket-events] h2").ShouldBe(["Activity"]);
        Texts(cut, "[data-ticket-event] [data-event-title]").ShouldBe(["HelpDesk User commented", "Regular User created the ticket"]);
        Texts(cut, "[data-ticket-event] [data-event-date]").ShouldBe(["Thursday, December 24, 2026 9:30 AM", "Sunday, December 20, 2026 7:05 PM"]);
        cut.FindAll("[data-ticket-event] [data-written-text]").Select(body => body.InnerHtml).ShouldBe(["<p>A <b>comment</b></p>"]);
        cut.Find("[data-ticket-back]").GetAttribute("href").ShouldBe("/tickets");
        _api.Received(1).GetTicketAsync(4, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-010")]
    public void A_ticket_without_a_due_date_an_assigned_user_or_a_priority_shows_none()
    {
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket() with
        {
            AssignedToName = "Admin User",
            Priority = null,
            DueDate = null,
            Subscribers = [],
            IsSubscribed = false,
            Files = ["notes.txt", "b-list.csv"],
        });

        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));

        cut.WaitForAssertion(() => Texts(cut, "[data-ticket-summary] > div")[0].ShouldBe("Software Problem"));
        Texts(cut, "[data-ticket-summary] > div")[1].ShouldBe("Assigned To: Admin User");
        cut.FindAll("[data-unassigned]").ShouldBeEmpty();
        Texts(cut, "[data-ticket-panel] dd")[1].ShouldBe(string.Empty);
        Texts(cut, "#watch").ShouldBe(["Watch"]);
        cut.Find("#watch").GetAttribute("title").ShouldBe("Watch Ticket");
        Texts(cut, "#attachmentsPanel h2").ShouldBe(["Files:"]);
        Texts(cut, "#attachmentsPanel li a").ShouldBe(["notes.txt", "b-list.csv"]);
        cut.Find("#attachmentsPanel li a").GetAttribute("href").ShouldBe("https://localhost:7028/api/file/4/notes.txt");
    }

    /// <summary>What a user typed is text, wherever it stands: no element comes of it, and it is read as it was typed.</summary>
    [Fact]
    [Trait("AC", "AC-14")]
    public void Markup_in_a_title_a_tag_a_name_and_a_file_name_is_shown_as_text()
    {
        const string Markup = "<script>window.injected = 1</script>";
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket() with
        {
            Title = Markup,
            Tags = [Markup],
            ProjectName = Markup,
            Category = Markup,
            AssignedToName = Markup,
            OwnerName = Markup,
            LastUpdateByName = Markup,
            Subscribers = [Markup],
            Events = [new(Markup, "commented", new DateTimeOffset(2026, 12, 24, 9, 30, 0, TimeSpan.FromHours(1)), null)],
            Files = [Markup],
        });

        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));

        cut.WaitForAssertion(() => Texts(cut, "[data-dv=page-header] h1, [data-ticket-project], [data-ticket-tags] li, [data-ticket-panel] dd > div:only-child, #attachmentsPanel li a")
            .Count(text => text == Markup).ShouldBe(6));
        Texts(cut, "[data-ticket-summary] > div").ShouldBe(
            [$"High Priority {Markup} Problem", $"Assigned To: {Markup}", $"Owned By: {Markup}", $"Updated by {Markup} at 12/24/2026 9:30 AM"]);
        Texts(cut, "[data-ticket-event] [data-event-title]").ShouldBe([$"{Markup} commented"]);
        cut.FindAll("script").ShouldBeEmpty();
    }

    /// <summary>The router looks for the main heading before the ticket is there, so the page gives it the focus once it stands.</summary>
    [Fact]
    [Trait("AC", "AC-36")]
    public void The_heading_gets_the_focus_when_the_ticket_stands_and_keeps_it_from_then_on()
    {
        _api.ChangeSubscriptionAsync(4, Arg.Any<CancellationToken>()).Returns(new TicketSubscriptionDto(false));
        var browser = Substitute.For<IBrowserDocument>();
        Services.RemoveAll<IBrowserDocument>();
        Services.AddSingleton(browser);
        var answer = new TaskCompletionSource<TicketDto>();
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(answer.Task);

        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        browser.DidNotReceive().FocusMainHeadingAsync();
        answer.SetResult(Ticket());
        cut.WaitForElement("#watch").Click();

        cut.WaitForAssertion(() => _api.Received(2).GetTicketAsync(4, Arg.Any<CancellationToken>()));
        browser.Received(1).FocusMainHeadingAsync();
    }

    /// <summary>An owner who is no user is named by nothing (written after the code, for the mutation check).</summary>
    [Fact]
    [Trait("Item", "P-010")]
    public void An_owner_who_is_no_user_is_named_by_nothing()
    {
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket() with { OwnerName = null });

        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));

        cut.WaitForAssertion(() => Texts(cut, "[data-ticket-summary] > div")[2].ShouldBe("Owned By:"));
    }

    [Fact]
    [Trait("Item", "P-010")]
    [Trait("AC", "AC-14")]
    public void The_watch_button_changes_the_subscription_and_shows_the_ticket_again()
    {
        _api.ChangeSubscriptionAsync(4, Arg.Any<CancellationToken>()).Returns(new TicketSubscriptionDto(false));
        var cut = Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4));
        cut.WaitForAssertion(() => Texts(cut, "#watch").ShouldBe(["Unwatch"]));
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).Returns(Ticket() with { Subscribers = ["Admin User"], IsSubscribed = false });

        cut.Find("#watch").Click();

        cut.WaitForAssertion(() => Texts(cut, "#watch").ShouldBe(["Watch"]));
        Texts(cut, "[data-ticket-panel] div:last-child > dd > div").ShouldBe(["Admin User"]);
        _api.Received(1).ChangeSubscriptionAsync(4, Arg.Any<CancellationToken>());
        _api.Received(2).GetTicketAsync(4, Arg.Any<CancellationToken>());
    }

    [Fact]
    [Trait("Item", "P-010")]
    public async Task A_ticket_that_does_not_exist_goes_to_the_ticket_center()
    {
        _api.GetTicketAsync(9, Arg.Any<CancellationToken>()).ThrowsAsync(await NotFoundAsync());
        var navigation = Services.GetRequiredService<BunitNavigationManager>();

        Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 9));

        navigation.Uri.ShouldBe("http://localhost/tickets");
    }

    [Fact]
    [Trait("Item", "P-010")]
    public void No_ticket_goes_to_the_ticket_center()
    {
        var navigation = Services.GetRequiredService<BunitNavigationManager>();

        Render<TicketPage>();

        navigation.Uri.ShouldBe("http://localhost/tickets");
        _api.DidNotReceiveWithAnyArgs().GetTicketAsync(default, default);
    }

    [Fact]
    [Trait("Item", "P-010")]
    public void A_failure_of_the_api_shows_the_error_page()
    {
        _api.GetTicketAsync(4, Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException("down"));

        Should.Throw<InvalidOperationException>(() => Render<TicketPage>(parameters => parameters.Add(page => page.TicketId, 4)));
    }

    private static async Task<ApiException> NotFoundAsync()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://localhost:7028/api/ticket/9");
        using var response = new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request };
        return await ApiException.Create(request, HttpMethod.Get, response, new RefitSettings());
    }

    private static List<string> Texts(IRenderedComponent<TicketPage> cut, string selector) =>
        [.. cut.FindAll(selector).Select(element => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))];

    private static TicketDto Ticket() => new(
        TicketId: 4,
        Title: "Fourth ticket",
        TicketStatus: "MoreInfo",
        TicketStatusName: "More Info",
        ProjectName: "NullSoft",
        Tags: ["test", "moretest"],
        Priority: "High",
        Category: "Software",
        TicketType: "Problem",
        AssignedToName: null,
        OwnerName: "Regular User",
        LastUpdateByName: "HelpDesk User",
        LastUpdateDate: new DateTimeOffset(2026, 12, 24, 9, 30, 0, TimeSpan.FromHours(1)),
        CurrentStatusSetByName: "Admin User",
        CurrentStatusDate: new DateTimeOffset(2026, 12, 23, 8, 0, 0, TimeSpan.FromHours(1)),
        CreatedByName: "Regular User",
        CreatedDate: new DateTimeOffset(2026, 12, 20, 19, 5, 0, TimeSpan.FromHours(1)),
        DueDate: new DateTimeOffset(2027, 1, 2, 0, 0, 0, TimeSpan.FromHours(1)),
        TargetDate: new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(1)),
        ResolutionDate: null,
        EstimatedDuration: 1.50m,
        ActualDuration: 2.25m,
        DetailsHtml: "<p>Some <strong>details</strong></p>",
        Subscribers: ["Admin User", "HelpDesk User"],
        IsSubscribed: true,
        Activities: [new("SupplyMoreInfo", "Provide Info"), new("ModifyAttachments", "Edit Attachments")],
        Events:
        [
            new("HelpDesk User", "commented", new DateTimeOffset(2026, 12, 24, 9, 30, 0, TimeSpan.FromHours(1)), "<p>A <b>comment</b></p>"),
            new("Regular User", "created the ticket", new DateTimeOffset(2026, 12, 20, 19, 5, 0, TimeSpan.FromHours(1)), null),
        ],
        Files: []);
}
