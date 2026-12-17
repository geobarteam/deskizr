using System.Globalization;
using System.Text.RegularExpressions;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Host.TicketDesk.Api.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Deskizr.Test.Integration.Tickets;

/// <summary>
/// Roadmap item P-022: the API's renderer of the ticket e-mail (DEV-16), each case with its expected value from the original's views
/// <c>Views/Emails/Ticket.Html.cshtml</c> and <c>Ticket.Text.cshtml</c>: what the parity tests' one ticket does not show (a priority, tags,
/// one project, no assignee, a comment, long details, a site root). Written after the code, for the mutation check (T-2).
/// </summary>
public sealed class TicketEmailRendererTests
{
    private static readonly CultureInfo s_english = CultureInfo.GetCultureInfo("en-US");
    private static readonly DateTimeOffset s_updated = new(2026, 3, 2, 14, 5, 0, TimeSpan.FromHours(1));

    [Fact]
    [Trait("Item", "P-022")]
    public async Task The_text_body_writes_the_ticket_as_the_original_s_text_view()
    {
        var details = new string('x', 120);
        var rendered = await RenderAsync(Ticket(details: $"<p>{details}</p>", assignedTo: null, priority: "High"), siteRoot: string.Empty, multiProject: false);

        rendered.Text.ShouldBe(
            "\n" + Rule + "\n" +
            "Ticket #7 - High Priority Hardware Problem\n" +
            "    Printer jams\n" +
            Rule + "\n" +
            "Status: Active\n" +
            "Assigned To: \n" +
            "Owner: Regular User\n" +
            "Updated by: HelpDesk User at 3/2/2026 2:05 PM\n" +
            "Details\n" +
            "\n" + new string('x', 100) + "\n\n...\n" +
            Rule + "\nActivity\n" + Rule + "\n\n" +
            "    HelpDesk User commented\n" +
            "        Monday, March 2, 2026 12:00 AM\n\n" +
            "    On my way\n" +
            Rule + "\n\n");
    }

    [Fact]
    [Trait("Item", "P-022")]
    public async Task The_html_body_links_the_ticket_under_the_site_root_and_shows_its_tags_project_and_comment()
    {
        var rendered = await RenderAsync(Ticket(details: "<p>Since this morning</p>", assignedTo: null, priority: "High"), siteRoot: "https://help.example.com/", multiProject: true);

        Regex.Matches(rendered.Html, "href=\"([^\"]*)\"").Select(match => match.Groups[1].Value).Distinct().ShouldBe(["https://help.example.com/ticket/7"]);
        rendered.Html.ShouldStartWith("<!DOCTYPE html>");
        rendered.Html.ShouldContain("<title>Ticket #7</title>");
        rendered.Html.ShouldContain("<span class=\"tag\">printer</span>");
        rendered.Html.ShouldContain("<span class=\"tag\">jam</span>");
        rendered.Html.ShouldContain("High Priority Hardware Problem");
        rendered.Html.ShouldContain("Project: Default");
        rendered.Html.ShouldContain("Assigned To: <span class=\"tag\">Unassigned</span>");
        rendered.Html.ShouldContain("<p>Since this morning</p>");
        rendered.Html.ShouldContain("<td style=\"font-family: monospace; font-size: 9pt;\"><p>On my way</p></td>");
    }

    [Fact]
    [Trait("Item", "P-022")]
    public async Task The_html_body_names_the_assignee_and_leaves_out_what_the_ticket_lacks()
    {
        var ticket = Ticket(details: "<p>Since this morning</p>", assignedTo: "Admin User", priority: null) with
        {
            Tags = [],
            Events = [new EmailTicketEvent("HelpDesk User", "created the ticket", s_updated, null)],
        };

        var rendered = await RenderAsync(ticket, siteRoot: string.Empty, multiProject: false);

        rendered.Html.ShouldContain("Assigned To: Admin User");
        rendered.Html.ShouldNotContain("class=\"tag\"");
        rendered.Html.ShouldNotContain("Project:");
        rendered.Html.ShouldNotContain("9pt;\">");
        rendered.Html.ShouldContain("<td> Hardware Problem</td>");
        rendered.Text.ShouldContain("Ticket #7 -  Hardware Problem\n");
        rendered.Text.ShouldContain("Assigned To: Admin User\n");
    }

    /// <summary>Details of exactly 100 characters are written whole; an event without a comment writes an empty comment line.</summary>
    [Fact]
    [Trait("Item", "P-022")]
    public async Task The_text_body_keeps_details_of_100_characters_and_an_event_without_a_comment()
    {
        var ticket = Ticket(details: new string('y', 100), assignedTo: "Admin User", priority: null) with
        {
            Events = [new EmailTicketEvent("HelpDesk User", "created the ticket", s_updated, null)],
        };

        var rendered = await RenderAsync(ticket, siteRoot: string.Empty, multiProject: false);

        rendered.Text.ShouldContain("Details\n\n" + new string('y', 100) + "\n" + Rule);
        rendered.Text.ShouldContain("12:00 AM\n\n    \n" + Rule);
    }

    private const string Rule = "----------------------------------------------------------------";

    private static EmailTicket Ticket(string details, string? assignedTo, string? priority) => new(
        7, "Printer jams", "Active", "Default", ["printer", "jam"], priority, "Hardware", "Problem", assignedTo, "Regular User", "HelpDesk User", s_updated,
        details, [new EmailTicketEvent("HelpDesk User", "commented", s_updated, "<p>On my way</p>")]);

    private static async Task<RenderedTicketEmail> RenderAsync(EmailTicket ticket, string siteRoot, bool multiProject)
    {
        await using var services = new ServiceCollection().BuildServiceProvider();
        return await new TicketEmailRenderer(services, NullLoggerFactory.Instance)
            .RenderAsync(new TicketEmail(ticket, siteRoot, multiProject, ForNewTicket: false, s_english, s_english), CancellationToken.None);
    }
}
