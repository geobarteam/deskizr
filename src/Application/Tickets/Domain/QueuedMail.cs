using System.Text.Json;

namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// The queued mail (DEV-14), stored as JSON in the queued item's message: the subject the original's e-mail view writes
/// (<c>Views/Emails/Ticket.cshtml:18</c>), what it was rendered from, and its HTML and text bodies, rendered when the item is queued, as the
/// original renders the mail then (<c>TicketEventNotificationExtensions.cs:75-92</c>; roadmap item P-022).
/// </summary>
public sealed record QueuedMail(string Subject, int TicketId, bool ForNewTicket, bool IsMultiProject, string? Html = null, string? Text = null)
{
    private static readonly JsonSerializerOptions s_options = new() { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };

    public string ToJson() => JsonSerializer.Serialize(this, s_options);

    /// <summary>The mail a queued item's message holds; null for a message that is none.</summary>
    public static QueuedMail? FromJson(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<QueuedMail>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
