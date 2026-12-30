namespace Deskizr.Contracts.Tickets;

/// <summary>
/// An activity's form (the original's <c>Views/TicketActivity/_ActivityForm.cshtml</c> and its partials): the activity, the label of its
/// button, whether its comment is required, the comment's editor (summernote, HTML, or Markdown), and for Assign, Re-assign and Pass the
/// help desk but the assignee by their display names and the priorities with the ticket's own (<c>_ChangeAssignment.cshtml</c>); for Edit
/// Attachments (roadmap item P-015, <c>_ModifyAttachments.cshtml</c>) whether the API runs in demo mode, its notice then in place of the
/// upload area.
/// </summary>
public sealed record TicketActivityFormDto(
    string Activity,
    string DisplayName,
    bool CommentRequired,
    bool IsHtml,
    UserOptionDto[]? AssignedUsers,
    string[]? Priorities,
    string? Priority,
    TicketEditFormDto? Edit = null,
    bool DemoMode = false);
