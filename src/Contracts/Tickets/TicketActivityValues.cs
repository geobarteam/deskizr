namespace Deskizr.Contracts.Tickets;

/// <summary>
/// An activity's post (the original's <c>TicketActivityController</c> actions): the comment, for Assign, Re-assign and Pass the user and the
/// priority chosen, for Provide Info whether the ticket is reactivated. Re-open has no value of its own: the original's form posts its box
/// under a name its action does not read, so a ticket is always re-opened unassigned. Edit Attachments (roadmap item P-015) sends the temporary
/// id of the files uploaded to its form and the attached files removed, their names joined by commas (the original's <c>tempId</c> and
/// <c>deleteFiles</c>).
/// </summary>
public sealed record TicketActivityValues(
    string? Comment,
    string? AssignedTo,
    string? Priority,
    bool Reactivate,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] TicketEditValues? Edit = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] Guid? TempId = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? DeleteFiles = null);
