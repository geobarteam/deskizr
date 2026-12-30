namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// A ticket as the search index takes it (roadmap item P-016; <c>TicketDesk.Search.Common/SearchIndexItem.cs</c>): its number and
/// project, title, details, tags and the comments of its events.
/// </summary>
public sealed record SearchIndexItem(int Id, int ProjectId, string Title, string Details, string[] Tags, string[] Events);
