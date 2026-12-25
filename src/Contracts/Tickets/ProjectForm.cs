using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;

namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The new and the edit project form (the original's <c>Project</c> model, <c>TicketDesk.Domain/Model/Project.cs</c>): the same fields,
/// labels and messages, from the same resources, on the client's form and on the API.
/// </summary>
public sealed record ProjectForm
{
    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [StringLength(100, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(DomainStrings.Project_Name), ResourceType = typeof(DomainStrings))]
    public string? ProjectName { get; set; }

    [StringLength(500, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(DomainStrings.Project_Description), ResourceType = typeof(DomainStrings))]
    public string? ProjectDescription { get; set; }
}
