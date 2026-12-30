namespace Deskizr.Application.Tickets.Domain;

/// <summary>An activity of the workflow by its name in an address, as the original's routes and buttons name it.</summary>
public static class TicketActivityNames
{
    /// <summary>The activity of the workflow, or Edit (P-013), named <paramref name="name"/>, exactly; false for any other name.</summary>
    public static bool TryParse(string? name, out TicketActivity activity)
    {
        activity = TicketWorkflow.Activities.Append(TicketActivity.EditTicketInfo).FirstOrDefault(found => found.ToString() == name);
        return activity != TicketActivity.None;
    }
}
