using Deskizr.Application.Tickets.Domain;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>
/// P-016: the search's pure rules. A result's details as the original's view writes them (<c>Views/Search/Index.cshtml</c>: the HTML's
/// tags removed, cut after 100 characters with a blank line and "..."), and a ticket as the index takes it (<c>TicketExtensions.ToSeachIndexItems</c>).
/// </summary>
public sealed class TicketSearchTests
{
    [Theory]
    [Trait("Item", "P-016")]
    [InlineData("<p>Some <strong>details</strong></p>", "Some details")]
    [InlineData("<p>one\ntwo</p><br/>", "one\ntwo")]
    [InlineData("", "")]
    public void The_details_lose_their_tags(string html, string expected) =>
        TicketSearch.DetailsText(html).ShouldBe(expected);

    [Theory]
    [Trait("Item", "P-016")]
    [InlineData(100, false)]
    [InlineData(101, true)]
    public void Details_longer_than_100_characters_are_cut_after_100(int length, bool cut)
    {
        var text = new string('x', length);

        TicketSearch.DetailsText($"<p>{text}</p>").ShouldBe(cut ? new string('x', 100) + "\n\n..." : text);
    }

    [Fact]
    [Trait("Item", "P-016")]
    public void A_ticket_is_indexed_with_its_tags_and_the_comments_of_its_events()
    {
        var ticket = new Ticket
        {
            TicketId = 7,
            ProjectId = 2,
            Title = "Printer jam",
            Details = "Paper stuck",
            TagList = "printer,office",
            CreatedBy = "u",
            Owner = "u",
            LastUpdateBy = "u",
            CurrentStatusSetBy = "u",
            TicketType = "Problem",
            Category = "Hardware",
        };
        ticket.TicketEvents.Add(new TicketEvent { EventBy = "u", EventDescription = "created", Comment = null });
        ticket.TicketEvents.Add(new TicketEvent { EventBy = "u", EventDescription = "commented", Comment = string.Empty });
        ticket.TicketEvents.Add(new TicketEvent { EventBy = "u", EventDescription = "commented", Comment = "<p>Cleared it</p>" });

        var item = TicketSearch.IndexItem(ticket);

        (item.Id, item.ProjectId, item.Title, item.Details).ShouldBe((7, 2, "Printer jam", "Paper stuck"));
        item.Tags.ShouldBe(["printer", "office"]);
        item.Events.ShouldBe(["<p>Cleared it</p>"]);
    }

    [Theory]
    [Trait("Item", "P-016")]
    [InlineData(null, "root|App_Data|ticketdesk-searchindex")]
    [InlineData("", "root|App_Data|ticketdesk-searchindex")]
    [InlineData("elsewhere", "elsewhere")]
    public void The_index_stands_in_the_folder_the_setting_names_else_in_App_Data(string? configured, string expected) =>
        SearchIndexSetting.From(configured, "root").Path.ShouldBe(System.IO.Path.Combine(expected.Split('|')));

    [Fact]
    [Trait("Item", "P-016")]
    public void A_ticket_without_tags_is_indexed_with_none()
    {
        var ticket = new Ticket { Title = "t", Details = "d", CreatedBy = "u", Owner = "u", LastUpdateBy = "u", CurrentStatusSetBy = "u", TicketType = "Problem", Category = "Hardware" };

        TicketSearch.IndexItem(ticket).Tags.ShouldBeEmpty();
    }
}
