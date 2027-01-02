using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Deskizr.Host.TicketDesk.Client.Shared.Design;

public sealed partial class TextEditor
{
    /// <summary>The text area of a ticket's details, on a new ticket and on Edit.</summary>
    public const string DetailsId = $"{IdStart}-ticketDetails";

    /// <summary>The text area of an activity's comment.</summary>
    public const string CommentId = $"{IdStart}-activity";

    /// <summary>What the Markdown editor's library asks the id of its text area to start with; the rest names its other parts.</summary>
    private const string IdStart = "wmd-input";

    /// <summary>The Markdown editor's buttons by the name in their id, each with its picture.</summary>
    private static readonly (string Button, string Icon)[] s_icons =
    [
        ("bold", Icons.Material.Outlined.FormatBold),
        ("italic", Icons.Material.Outlined.FormatItalic),
        ("link", Icons.Material.Outlined.InsertLink),
        ("quote", Icons.Material.Outlined.FormatQuote),
        ("code", Icons.Material.Outlined.Code),
        ("image", Icons.Material.Outlined.Image),
        ("olist", Icons.Material.Outlined.FormatListNumbered),
        ("ulist", Icons.Material.Outlined.FormatListBulleted),
        ("heading", Icons.Material.Outlined.Title),
        ("hr", Icons.Material.Outlined.HorizontalRule),
        ("undo", Icons.Material.Outlined.Undo),
        ("redo", Icons.Material.Outlined.Redo),
    ];

    /// <summary><see cref="DetailsId"/> or <see cref="CommentId"/>, by which the script finds the editor and the form's label its text area.</summary>
    [Parameter, EditorRequired]
    public string Id { get; set; } = string.Empty;

    /// <summary>The name of the text area in its form.</summary>
    [Parameter, EditorRequired]
    public string Name { get; set; } = string.Empty;

    /// <summary>The formatted editor, otherwise the Markdown editor.</summary>
    [Parameter, EditorRequired]
    public bool IsHtml { get; set; }

    /// <summary>The text the editor starts with.</summary>
    [Parameter]
    public string? Value { get; set; }

    [Parameter, EditorRequired]
    public string EditText { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string PreviewText { get; set; } = string.Empty;

    /// <summary>The height of the Markdown editor's text area, in pixels.</summary>
    [Parameter]
    public int Height { get; set; } = 200;

    private string Suffix => Id[IdStart.Length..];
}
