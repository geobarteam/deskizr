using System.ComponentModel.DataAnnotations;
using EditTexts = Deskizr.Contracts.Localization.Views.ProjectSettings.Edit;

namespace Deskizr.Contracts.Tickets;

/// <summary>The delete dialog's choice: the project the tickets move to, required.</summary>
public sealed record ReassignProject
{
    [Required(ErrorMessageResourceName = nameof(EditTexts.ProjectRequired), ErrorMessageResourceType = typeof(EditTexts))]
    public int? ReassignTo { get; set; }
}
