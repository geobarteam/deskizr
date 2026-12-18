namespace Deskizr.Contracts.Tickets;

/// <summary>An edit's outcome: false when nothing changed, and the original then shows the edit page again.</summary>
public sealed record ProjectSavedDto(bool Saved);
