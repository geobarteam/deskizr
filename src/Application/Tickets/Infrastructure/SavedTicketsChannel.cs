using System.Threading.Channels;

namespace Deskizr.Application.Tickets.Infrastructure;

/// <summary>The tickets saved and not yet indexed, for the API's life (DEV-13): the hosted service of the API reads them.</summary>
public sealed class SavedTicketsChannel
{
    private readonly Channel<int[]> _saved = Channel.CreateUnbounded<int[]>();

    public ChannelReader<int[]> Reader => _saved.Reader;

    public void Add(int[] ticketIds) => _saved.Writer.TryWrite(ticketIds);
}
