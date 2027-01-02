using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;
using ActivityTexts = Deskizr.Contracts.Localization.Views.TicketActivity.Strings;
using ModelStrings = Deskizr.Contracts.Localization.Models.Strings;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed partial class ActivityForm
{
    /// <summary>What the API gives for the activity: its name, its lists and whether files can be uploaded.</summary>
    [Parameter, EditorRequired]
    public TicketActivityFormDto Form { get; set; } = default!; // set by the page

    /// <summary>What the fields hold.</summary>
    [Parameter, EditorRequired]
    public TicketActivityInput Input { get; set; } = default!; // set by the page

    /// <summary>The comment's message, or null.</summary>
    [Parameter]
    public string? CommentError { get; set; }

    [Parameter]
    public EventCallback OnSubmit { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    /// <summary>The status box of Provide Info and of Re-open, or null for another activity.</summary>
    private (string Id, string Group, string Label, string Help)? Box => Form.Activity switch
    {
        "SupplyMoreInfo" => ("reactivate", ActivityTexts.SupplyMoreInfo_Label, ActivityTexts.SupplyMoreInfo_ReactivateTicket, ActivityTexts.SupplyMoreInfo_Instructions),
        "ReOpen" => ("assignToMe", ActivityTexts.ReOpen_Label, ActivityTexts.ReOpen_AssignToMe, ActivityTexts.ReOpen_Instructions),
        _ => null,
    };

    private static string PriorityText(string? priority) => string.IsNullOrEmpty(priority) ? ModelStrings.SelectList_DefaultItem : priority;

    private string? NameOf(string? id) => Form.AssignedUsers?.FirstOrDefault(user => user.Id == id)?.DisplayName;
}
