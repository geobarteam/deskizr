using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Shared.Design;

public sealed partial class DetailList
{
    /// <summary>The labels in their order, each with its values, shown as text.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<(string Label, string?[] Values)> Items { get; set; } = [];
}
