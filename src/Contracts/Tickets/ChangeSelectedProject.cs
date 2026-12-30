namespace Deskizr.Contracts.Tickets;

/// <summary>The API's own command: the signed-in user's choice in the project menu.</summary>
public sealed record ChangeSelectedProject(string UserId, int ProjectId);
