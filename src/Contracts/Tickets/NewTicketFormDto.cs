namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The new ticket form (the original's <c>TicketController.New</c> and <c>Views/Ticket/New.cshtml</c>): the editor of the settings
/// (summernote, HTML, or Markdown), the projects by name and whether there are more than one, the project chosen first (the only one, or
/// the user's selected project, 0 for none), the settings' lists, and what the user's role and the permissions allow: the priority list,
/// the tags, the owners (null when the user may not set one) with the user first chosen, the help desk to assign (null when the user may
/// not assign); in demo mode the upload area is replaced by its notice.
/// </summary>
public sealed record NewTicketFormDto(
    bool IsHtml,
    bool IsMultiProject,
    int ProjectId,
    ProjectMenuItemDto[] Projects,
    string[] TicketTypes,
    string[] Categories,
    string[]? Priorities,
    bool AllowEditTags,
    UserOptionDto[]? Owners,
    string Owner,
    UserOptionDto[]? AssignedUsers,
    bool DemoMode);
