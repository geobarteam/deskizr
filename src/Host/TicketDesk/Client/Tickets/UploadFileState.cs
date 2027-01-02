namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>Where a file of an upload area stands.</summary>
public enum UploadFileState
{
    /// <summary>The ticket has it already.</summary>
    Attached,

    /// <summary>On its way to the API.</summary>
    Sending,

    /// <summary>At the API, pending until the form is sent.</summary>
    Sent,

    /// <summary>Not at the API: refused, too large or not readable.</summary>
    Failed,
}
