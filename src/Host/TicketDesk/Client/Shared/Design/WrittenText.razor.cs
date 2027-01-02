using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Shared.Design;

public sealed partial class WrittenText
{
    /// <summary>The text as sanitized HTML, as the API answers it.</summary>
    [Parameter, EditorRequired]
    public string Html { get; set; } = string.Empty;

    /// <summary>Further attributes of the place, such as its id.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? Attributes { get; set; }
}
