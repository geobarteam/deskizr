namespace Deskizr.Contracts.Tickets;

/// <summary>
/// A delete's outcome: back to the list when the project was removed or did not exist; otherwise (one project only, or no project to
/// move the tickets to) the original shows the project's edit page again.
/// </summary>
public sealed record ProjectDeletedDto(bool BackToList);
