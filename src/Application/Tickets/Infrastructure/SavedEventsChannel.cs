using System.Threading.Channels;
using Deskizr.Contracts.Tickets;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>The events saved and not yet queued as notifications, for the API's life (DEV-13): the hosted service of the API reads them.</summary>
public sealed class SavedEventsChannel
{
    private readonly Channel<QueueTicketNotifications> _saved = Channel.CreateUnbounded<QueueTicketNotifications>();

    public ChannelReader<QueueTicketNotifications> Reader => _saved.Reader;

    public void Add(QueueTicketNotifications events) => _saved.Writer.TryWrite(events);
}
