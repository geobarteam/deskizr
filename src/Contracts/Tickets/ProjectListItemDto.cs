namespace Deskizr.Contracts.Tickets;

/// <summary>A project of the project list (the original's <c>ProjectListViewModelItem</c>): its name, its description and its number of tickets.</summary>
public sealed record ProjectListItemDto(int ProjectId, string ProjectName, string? ProjectDescription, int NumberOfTickets);
