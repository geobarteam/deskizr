namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The demo data the original seeds (<c>TicketDesk.Domain/Migrations/DemoDataManager.cs:38-119</c>): the NullSoft project and 37
/// tickets in the first project, each with its create event and its two tags.
/// </summary>
public static class DemoData
{
    public const string RegularUser = "17f78f38-fa68-445f-90de-38896140db28";
    public const string AdminUser = "64165817-9cb5-472f-8bfb-6a35ca54be6a";
    public const string StaffUser = "72bdddfb-805a-4883-94b9-aa494f5f52dc";

    private const string Details =
        "Lorem ipsum dolor sit amet, consectetur adipiscing elit fusce vel sapien elit in malesuada semper mi, id sollicitudin urna fermentum ut fusce varius nisl ac ipsum gravida vel pretium tellus.";

    /// <summary>The project the demo data adds beside the Default project.</summary>
    public static Project Project() => new() { ProjectName = "NullSoft", ProjectDescription = "NullSoft Rocks" };

    /// <summary>
    /// The demo tickets, in the order the original adds them, in <paramref name="project"/>, dated from <paramref name="now"/> (the
    /// server's local time) and each created by an event described as <paramref name="createdDescription"/>.
    /// </summary>
    public static IReadOnlyList<Ticket> Tickets(Project project, DateTimeOffset now, string createdDescription)
    {
        var tickets = new List<Ticket> { NewTicket(project, "Test Unassigned Ticket", "Problem", "Hardware", RegularUser, null, TicketStatus.Active, now, now, now, createdDescription) };
        string[] titles =
            ["A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "A1", "B1", "C1", "D1", "E1", "F1", "G1", "H1", "I1", "J1", "K1", "L1", "M1", "N1", "O1", "P1", "Q1", "R1"];
        var n = 0;
        foreach (var title in titles)
        {
            n--;
            var even = Math.Abs(n) % 2 == 0;
            var date = now.AddDays(n);
            tickets.Add(NewTicket(
                project,
                $"Test Ticket {title}",
                even ? "Question" : "Problem",
                even ? "Hardware" : "Software",
                even ? AdminUser : RegularUser,
                AdminUser,
                title == "L" ? TicketStatus.Closed : TicketStatus.Active,
                date,
                date.AddHours(2),
                now,
                createdDescription));
        }

        return tickets;
    }

    private static Ticket NewTicket(
        Project project, string title, string type, string category, string createdBy, string? assignedTo, TicketStatus status,
        DateTimeOffset statusDate, DateTimeOffset lastUpdate, DateTimeOffset eventDate, string createdDescription)
    {
        var ticket = new Ticket
        {
            Project = project,
            Title = title,
            AffectsCustomer = false,
            AssignedTo = assignedTo,
            Category = category,
            CreatedBy = createdBy,
            TicketStatus = status,
            CurrentStatusDate = statusDate,
            CurrentStatusSetBy = StaffUser,
            Details = Details,
            IsHtml = false,
            LastUpdateBy = StaffUser,
            LastUpdateDate = lastUpdate,
            Owner = createdBy,
            Priority = "Low",
            TagList = "test,moretest",
            TicketType = type,
        };
        ticket.TicketTags.Add(new TicketTag { TagName = "test" });
        ticket.TicketTags.Add(new TicketTag { TagName = "moretest" });
        ticket.TicketEvents.Add(new TicketEvent
        {
            ForActivity = TicketActivity.Create,
            EventBy = createdBy,
            EventDate = eventDate,
            EventDescription = createdDescription,
            IsHtml = false,
        });
        return ticket;
    }
}
