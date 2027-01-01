using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Shared;

public sealed partial class PagerBar
{
    /// <summary>The items, in their order.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<PagerItem> Items { get; set; } = [];

    /// <summary>Called with the page an item opens.</summary>
    [Parameter]
    public EventCallback<int> OnPage { get; set; }

    /// <summary>An item keeps its button, and with it the focus, when the page changes; only an ellipsis may stand there twice.</summary>
    private string KeyOf(int index) => Items[index].Ellipsis ? $"{Items[index].Text}{index}" : Items[index].Text;

    private Task OpenAsync(PagerItem item) => item.Page is { } page ? OnPage.InvokeAsync(page) : Task.CompletedTask;
}
