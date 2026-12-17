using Refit;

namespace Deskizr.Contracts.Tickets;

/// <summary>A ticket's page for the ticket users (roadmap item P-010): the route equals the controller's.</summary>
public interface ITicketApi
{
    /// <summary>The form of an activity (roadmap item P-012); 404 for a ticket or an activity that does not exist.</summary>
    [Get("/api/ticket/{ticketId}/activity/{activity}")]
    Task<TicketActivityFormDto> GetActivityFormAsync(int ticketId, string activity, CancellationToken cancellationToken);

    /// <summary>Performs the activity; 204, 403 when the ticket's state and the user's role do not allow it, 404 for a ticket or an activity that does not exist.</summary>
    [Post("/api/ticket/{ticketId}/activity/{activity}")]
    Task PerformActivityAsync(int ticketId, string activity, [Body] TicketActivityValues values, CancellationToken cancellationToken);

    /// <summary>The new ticket form of the user (roadmap item P-011).</summary>
    [Get("/api/ticket/new")]
    Task<NewTicketFormDto> GetNewTicketFormAsync(CancellationToken cancellationToken);

    /// <summary>Creates the ticket; 400 with each field's messages for a form that is not valid.</summary>
    [Post("/api/ticket/new")]
    Task<CreatedTicketDto> CreateTicketAsync([Body] NewTicket ticket, CancellationToken cancellationToken);

    /// <summary>The ticket; 404 for a ticket that does not exist.</summary>
    [Get("/api/ticket/{ticketId}")]
    Task<TicketDto> GetTicketAsync(int ticketId, CancellationToken cancellationToken);

    /// <summary>Subscribes the user to the ticket, or ends the subscription; 404 for a ticket that does not exist.</summary>
    [Post("/api/ticket/{ticketId}/change-subscription")]
    Task<TicketSubscriptionDto> ChangeSubscriptionAsync(int ticketId, CancellationToken cancellationToken);
}
