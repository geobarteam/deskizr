using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;

namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The new ticket form's post (the original's <c>Ticket</c> as <c>TicketController.New</c> binds it): the same fields, the same labels
/// and messages, from the same resources (<c>TicketDesk.Domain/Model/Ticket.cs</c>), on the client's form and on the API. The dates and
/// the durations are the text typed, read in the request's culture; a date that is none is left empty, as the original's
/// <c>DueDateAsString</c> leaves it. A field the form does not show is not sent: no priority, no owner (the user), nobody assigned.
/// </summary>
public sealed record NewTicket
{
    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(DomainStrings.TicketProject), ResourceType = typeof(DomainStrings))]
    public int? ProjectId { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [StringLength(500, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(DomainStrings.TicketTitle), ResourceType = typeof(DomainStrings))]
    public string? Title { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [StringLength(50, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(DomainStrings.TicketTicketType), ResourceType = typeof(DomainStrings))]
    public string? TicketType { get; set; }

    [Required(ErrorMessageResourceName = nameof(Validation.FieldRequired), ErrorMessageResourceType = typeof(Validation))]
    [StringLength(50, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(DomainStrings.TicketCategory), ResourceType = typeof(DomainStrings))]
    public string? Category { get; set; }

    [StringLength(25, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(DomainStrings.TicketPriority), ResourceType = typeof(DomainStrings))]
    public string? Priority { get; set; }

    public bool AffectsCustomer { get; set; }

    public string? DueDate { get; set; }

    public string? TargetDate { get; set; }

    public string? ResolutionDate { get; set; }

    [Number]
    [Display(Name = nameof(DomainStrings.TicketEstimatedDuration), ResourceType = typeof(DomainStrings))]
    public string? EstimatedDuration { get; set; }

    [Number]
    [Display(Name = nameof(DomainStrings.TicketActualDuration), ResourceType = typeof(DomainStrings))]
    public string? ActualDuration { get; set; }

    [StringLength(100, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(DomainStrings.TicketTagList), ResourceType = typeof(DomainStrings))]
    public string? TagList { get; set; }

    /// <summary>Required with the message the original's editor shows (<c>data-val-required=""</c>, <c>Strings.RequiredField</c>).</summary>
    [Required(ErrorMessageResourceName = nameof(ControllerStrings.RequiredField), ErrorMessageResourceType = typeof(ControllerStrings))]
    public string? Details { get; set; }

    public bool IsHtml { get; set; }

    [StringLength(256, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(DomainStrings.TicketOwner), ResourceType = typeof(DomainStrings))]
    public string? Owner { get; set; }

    [StringLength(256, ErrorMessageResourceName = nameof(Validation.FieldMaximumLength), ErrorMessageResourceType = typeof(Validation))]
    [Display(Name = nameof(DomainStrings.TicketAssignedTo), ResourceType = typeof(DomainStrings))]
    public string? AssignedTo { get; set; }

    /// <summary>The temporary id of the files uploaded to the form (roadmap item P-015, the original's hidden <c>tempId</c>), attached once the ticket is saved; none in demo mode.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? TempId { get; set; }
}
