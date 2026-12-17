using System.ComponentModel.DataAnnotations;
using Deskizr.Contracts.Localization;
using Refit;
using ControllerStrings = Deskizr.Contracts.Localization.Controllers.Strings;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;

namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The domain data a start of the API seeds (roadmap item P-003): on a new database the Default project and, in demo mode, the demo
/// data; with <paramref name="ResetDemoData"/> the demo data again on every start (the original's
/// <c>TicketDesk.Domain/Migrations/Configuration.cs:31-44</c> and <c>TicketDesk.Web.Client/App_Start/DatabaseConfig.cs:47-75, 121-129</c>).
/// </summary>
public sealed record SeedTicketData(bool DemoMode, bool ResetDemoData);

/// <summary>
/// The tag names that start with <paramref name="Term"/> (roadmap item P-007); no term, no names, as the original's
/// <c>StartsWith(null)</c> matches none.
/// </summary>
public sealed record GetTagList(string? Term);

/// <summary>One suggestion of the tag picker, in the shape select2 reads: the tag name as its id and as its text.</summary>
public sealed record TagSuggestionDto(string Id, string Text);

/// <summary>
/// The API's own query (roadmap item P-008): one page of one of the signed-in user's ticket lists. No list name: the first list of the
/// user's role, as the original's <c>TicketCenterController.Index</c> chooses it.
/// </summary>
public sealed record GetTicketList(string UserId, bool IsHelpDeskUser, string? ListName, int Page);

/// <summary>
/// The filter bar's post (the original's <c>/tickets/filterList</c>): the page size and the status, owner and assigned filters of a list,
/// each value as the original's select lists name it (<c>Any</c>, <c>Open</c> or a status; <c>anyone</c> or a user id; <c>anyone</c>,
/// <c>unassigned</c> or a user id). An empty value leaves its filter as it is.
/// </summary>
public sealed record FilterTicketList(string ListName, int PageSize, string? TicketStatus, string? Owner, string? AssignedTo);

/// <summary>
/// A click on a column's header (the original's <c>/tickets/sortList</c>): with <paramref name="IsMultiSort"/> (a shift+click) the column
/// is added to the sort or taken out of it, otherwise it becomes the only sort or its direction flips. <paramref name="Page"/> is the page
/// shown after it.
/// </summary>
public sealed record SortTicketList(string ListName, int Page, string ColumnName, bool IsMultiSort);

/// <summary>The API's own command: the filter bar's post for the signed-in user.</summary>
public sealed record ChangeTicketListFilter(string UserId, bool IsHelpDeskUser, FilterTicketList Filter);

/// <summary>The API's own command: a header's click for the signed-in user.</summary>
public sealed record ChangeTicketListSort(string UserId, bool IsHelpDeskUser, SortTicketList Sort);

/// <summary>The API's own command: the signed-in user's lists back to their defaults (the original's <c>/tickets/reset-user-lists</c>).</summary>
public sealed record ResetTicketLists(string UserId, bool IsHelpDeskUser);

/// <summary>
/// What the ticket center shows of one list (the original's <c>TicketCenterListViewModel</c> with its <c>FilterBarViewModel</c>): the
/// user's lists for the menu, the list's sort and filters, one page of its tickets with the paging, whether the project of each ticket is
/// shown (more than one project), and the users the owner and assigned filters offer.
/// </summary>
public sealed record TicketListDto(
    string ListName,
    TicketListMenuEntryDto[] Lists,
    TicketListSortColumnDto[] SortColumns,
    TicketListFilterDto Filter,
    TicketListItemDto[] Tickets,
    int Page,
    int PageCount,
    int TotalItemCount,
    bool DisplayProjects,
    UserOptionDto[] Owners,
    UserOptionDto[] AssignedUsers);

/// <summary>A list of the menu: its name, as in its address, and the name it shows.</summary>
public sealed record TicketListMenuEntryDto(string ListName, string DisplayName);

/// <summary>A column of a list's sort, in the sort's order.</summary>
public sealed record TicketListSortColumnDto(string ColumnName, bool Descending);

/// <summary>
/// The filter bar's values as its select lists show them selected, and which of the three filters the list does not let the user change.
/// </summary>
public sealed record TicketListFilterDto(
    int PageSize,
    string TicketStatus,
    string Owner,
    string AssignedTo,
    bool TicketStatusDisabled,
    bool OwnerDisabled,
    bool AssignedToDisabled);

/// <summary>
/// A row of a list: the owner and the assigned user by their display names (empty for an unknown or no user), the status by its name
/// (<c>Active</c>, <c>MoreInfo</c>, <c>Resolved</c>, <c>Closed</c>), the dates as stored, and whether the ticket is due today or overdue.
/// </summary>
public sealed record TicketListItemDto(
    int TicketId,
    string Title,
    string? ProjectName,
    string TicketStatus,
    string? OwnerName,
    string? AssignedToName,
    string TicketType,
    string Category,
    string? Priority,
    DateTimeOffset? TargetDate,
    DateTimeOffset? DueDate,
    DateTimeOffset CreatedDate,
    DateTimeOffset LastUpdateDate,
    bool IsDue,
    bool IsOverDue);

/// <summary>A user a filter offers: the user's id, the value the filter posts, and the user's display name.</summary>
public sealed record UserOptionDto(string Id, string DisplayName);

/// <summary>The API's own query (roadmap item P-009): the project menu of the signed-in user.</summary>
public sealed record GetProjectMenu(string UserId);

/// <summary>
/// The project menu (the original's <c>NavigationController.ProjectMenu</c>): the projects by name, none when there are fewer than two
/// (no menu), and the user's selected project, 0 for all projects or for a selected project that no longer exists.
/// </summary>
public sealed record ProjectMenuDto(int SelectedProjectId, ProjectMenuItemDto[] Projects);

/// <summary>A project of the menu.</summary>
public sealed record ProjectMenuItemDto(int ProjectId, string ProjectName);

/// <summary>A choice in the project menu (the original's <c>/navigation/change-project/{projectId}</c>): a project, or 0 for all projects.</summary>
public sealed record ChangeProject(int ProjectId);

/// <summary>The API's own command: the signed-in user's choice in the project menu.</summary>
public sealed record ChangeSelectedProject(string UserId, int ProjectId);

/// <summary>
/// The API's own query (roadmap item P-010): one ticket as the signed-in ticket user sees it on its page, with the activities the user may
/// use on it (the original's <c>TdDomainSecurityProviderBase.GetValidTicketActivities</c>), the administrators acting as the owner too.
/// </summary>
public sealed record GetTicket(string UserId, bool IsAdministrator, bool IsHelpDeskUser, int TicketId);

/// <summary>
/// A ticket's page (the original's <c>Views/Ticket/Index.cshtml</c> with <c>_TicketDetails</c>, <c>_TicketEvents</c>, <c>_TicketFiles</c>
/// and the activity buttons): the users by their display names (null for no or an unknown user), the status by its name and its display
/// name, the dates as stored, the details and each comment as sanitized HTML, the events newest first, the files by name.
/// </summary>
public sealed record TicketDto(
    int TicketId,
    string Title,
    string TicketStatus,
    string TicketStatusName,
    string? ProjectName,
    string[] Tags,
    string? Priority,
    string Category,
    string TicketType,
    string? AssignedToName,
    string? OwnerName,
    string? LastUpdateByName,
    DateTimeOffset LastUpdateDate,
    string? CurrentStatusSetByName,
    DateTimeOffset CurrentStatusDate,
    string? CreatedByName,
    DateTimeOffset CreatedDate,
    DateTimeOffset? DueDate,
    DateTimeOffset? TargetDate,
    DateTimeOffset? ResolutionDate,
    decimal? EstimatedDuration,
    decimal? ActualDuration,
    string DetailsHtml,
    string[] Subscribers,
    bool IsSubscribed,
    TicketActivityDto[] Activities,
    TicketEventDto[] Events,
    string[] Files);

/// <summary>An activity the user may use on the ticket: its name (<c>AddComment</c>, <c>TakeOver</c>…) and the label of its button.</summary>
public sealed record TicketActivityDto(string Name, string DisplayName);

/// <summary>An event of a ticket's history: who, what, when, and its comment as sanitized HTML, null when it has none.</summary>
public sealed record TicketEventDto(string? EventByName, string? EventDescription, DateTimeOffset EventDate, string? CommentHtml);

/// <summary>The API's own command: the signed-in user's watch button on a ticket (the original's <c>/ticket/change-ticket-subscription</c>).</summary>
public sealed record ChangeTicketSubscription(string UserId, int TicketId);

/// <summary>Whether the user watches the ticket after the change.</summary>
public sealed record TicketSubscriptionDto(bool IsSubscribed);

/// <summary>
/// The API's own query (roadmap item P-011): the new ticket form of the signed-in ticket user, in demo mode or not (the original's
/// <c>ticketdesk:DemoModeEnabled</c>).
/// </summary>
public sealed record GetNewTicketForm(string UserId, bool IsHelpDeskUser, bool DemoMode);

/// <summary>
/// The new ticket form (the original's <c>TicketController.New</c> and <c>Views/Ticket/New.cshtml</c>): the editor of the settings
/// (summernote, HTML, or Markdown), the projects by name and whether there are more than one, the project chosen first (the only one, or
/// the user's selected project, 0 for none), the settings' lists, and what the user's role and the permissions allow: the priority list,
/// the tags, the owners (null when the user may not set one) with the user first chosen, the help desk to assign (null when the user may
/// not assign); in demo mode the upload area is replaced by its notice.
/// </summary>
public sealed record NewTicketFormDto(
    bool IsHtml,
    bool IsMultiProject,
    int ProjectId,
    ProjectMenuItemDto[] Projects,
    string[] TicketTypes,
    string[] Categories,
    string[]? Priorities,
    bool AllowEditTags,
    UserOptionDto[]? Owners,
    string Owner,
    UserOptionDto[]? AssignedUsers,
    bool DemoMode);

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

/// <summary>
/// A number as the original's form checks it before it posts (jQuery Validation's <c>number</c> rule, which MVC's unobtrusive validation
/// puts on a decimal field): digits with an optional minus, thousands by commas and decimals after a dot; nothing typed is no error.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed partial class NumberAttribute : ValidationAttribute
{
    public NumberAttribute()
        : base("The field {0} must be a number.")
    {
    }

    public override bool IsValid(object? value) => value is not string text || text.Length == 0 || NumberPattern().IsMatch(text);

    [System.Text.RegularExpressions.GeneratedRegex(@"^(?:-?\d+|-?\d{1,3}(?:,\d{3})+)?(?:\.\d+)?$")]
    private static partial System.Text.RegularExpressions.Regex NumberPattern();
}

/// <summary>The API's own command: the new ticket form's post by the signed-in user.</summary>
public sealed record CreateTicket(string UserId, NewTicket Ticket);

/// <summary>The ticket created, whose page the client opens next.</summary>
public sealed record CreatedTicketDto(int TicketId);

/// <summary>
/// The API's own query (roadmap item P-012): the form of one activity on a ticket (the original's <c>/ticket-activity/load-activity</c>).
/// </summary>
public sealed record GetTicketActivityForm(int TicketId, string Activity, bool IsHelpDeskUser = false, bool DemoMode = false);

/// <summary>
/// An activity's form (the original's <c>Views/TicketActivity/_ActivityForm.cshtml</c> and its partials): the activity, the label of its
/// button, whether its comment is required, the comment's editor (summernote, HTML, or Markdown), and for Assign, Re-assign and Pass the
/// help desk but the assignee by their display names and the priorities with the ticket's own (<c>_ChangeAssignment.cshtml</c>); for Edit
/// Attachments (roadmap item P-015, <c>_ModifyAttachments.cshtml</c>) whether the API runs in demo mode, its notice then in place of the
/// upload area.
/// </summary>
public sealed record TicketActivityFormDto(
    string Activity,
    string DisplayName,
    bool CommentRequired,
    bool IsHtml,
    UserOptionDto[]? AssignedUsers,
    string[]? Priorities,
    string? Priority,
    TicketEditFormDto? Edit = null,
    bool DemoMode = false);

/// <summary>
/// Edit's fields (roadmap item P-013; the original's <c>Views/TicketActivity/_EditTicketInfo.cshtml</c>): the projects by name when there are
/// more than one, the ticket's values as the form shows them (the dates as short dates and the durations as numbers in the request's culture),
/// the settings' lists, and what the user's role and the permissions allow: the priority list (null when not), the tags (null when not), the
/// owners, every ticket user by display name (null when not). The details are edited in the ticket's own editor (summernote when HTML).
/// </summary>
public sealed record TicketEditFormDto(
    bool IsMultiProject,
    ProjectMenuItemDto[] Projects,
    int ProjectId,
    string Title,
    string[] TicketTypes,
    string TicketType,
    string[] Categories,
    string Category,
    string[]? Priorities,
    string? Priority,
    string[]? Tags,
    string DueDate,
    string TargetDate,
    string ResolutionDate,
    string EstimatedDuration,
    string ActualDuration,
    bool IsHtml,
    string Details,
    UserOptionDto[]? Owners,
    string Owner);

/// <summary>
/// Edit's post (the original's <c>TicketActivityController.EditTicketInfo</c> parameters): each value as the form sends it, null for a field
/// the form does not show; the durations as typed, read in the server's culture as the original's binding reads them.
/// </summary>
public sealed record TicketEditValues(
    int ProjectId,
    string? Title,
    string? TicketType,
    string? Category,
    string? Priority,
    string? TagList,
    string? DueDate,
    string? TargetDate,
    string? ResolutionDate,
    string? EstimatedDuration,
    string? ActualDuration,
    string? Details,
    string? Owner);

/// <summary>
/// An activity's post (the original's <c>TicketActivityController</c> actions): the comment, for Assign, Re-assign and Pass the user and the
/// priority chosen, for Provide Info whether the ticket is reactivated. Re-open has no value of its own: the original's form posts its box
/// under a name its action does not read, so a ticket is always re-opened unassigned. Edit Attachments (roadmap item P-015) sends the temporary
/// id of the files uploaded to its form and the attached files removed, their names joined by commas (the original's <c>tempId</c> and
/// <c>deleteFiles</c>).
/// </summary>
public sealed record TicketActivityValues(
    string? Comment,
    string? AssignedTo,
    string? Priority,
    bool Reactivate,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] TicketEditValues? Edit = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] Guid? TempId = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? DeleteFiles = null);

/// <summary>The API's own command: the signed-in ticket user performs an activity on a ticket; Edit Attachments does nothing in demo mode (P-015).</summary>
public sealed record PerformTicketActivity(
    string UserId, bool IsAdministrator, bool IsHelpDeskUser, int TicketId, string Activity, TicketActivityValues Values, bool DemoMode = false);

/// <summary>
/// A file uploaded to a form (roadmap item P-015; the original's dropzone post to <c>/file/upload</c>): the form's temporary id, the file's
/// name and its bytes, sent as JSON (DEV-7).
/// </summary>
public sealed record AttachmentUpload(Guid TempId, string FileName, byte[] Content);

/// <summary>The API's own command: an upload by a ticket user, stored as a pending file, or ignored in demo mode.</summary>
public sealed record UploadPendingAttachment(AttachmentUpload Upload, bool DemoMode);

/// <summary>A pending file removed from a form (the original's <c>/file/delete</c>): the form's temporary id and the file's name.</summary>
public sealed record DeletePendingAttachment(Guid TempId, string FileName);

/// <summary>The API's own query: the files attached to a ticket (the original's <c>/file/get-attachments-info</c> with an id).</summary>
public sealed record GetAttachmentsInfo(int TicketId);

/// <summary>A file attached to a ticket, by name and size in bytes.</summary>
public sealed record AttachmentFileDto(string Name, long Size);

/// <summary>
/// A file of the attachment info (<c>FileController.GetAttachmentsInfo</c>): its name, its size in bytes, attached (true) or pending, its
/// content type by its extension, and the address it downloads from.
/// </summary>
public sealed record AttachmentInfoDto(string Name, long Size, bool IsAttached, string Type, string Url);

/// <summary>The API's own query: one file attached to a ticket, to download (the original's <c>/file/&lt;id&gt;/&lt;name&gt;</c>).</summary>
public sealed record GetAttachedFile(int TicketId, string FileName);

/// <summary>The attachments' API for the ticket users (roadmap item P-015): the route equals the controller's.</summary>
public interface IFileApi
{
    /// <summary>Stores the file as pending under the form's temporary id; nothing in demo mode.</summary>
    [Post("/api/file/upload")]
    Task UploadAsync([Body] AttachmentUpload upload, CancellationToken cancellationToken);

    /// <summary>Removes a pending file of the form.</summary>
    [Post("/api/file/delete")]
    Task DeleteAsync([Body] DeletePendingAttachment removal, CancellationToken cancellationToken);

    /// <summary>The files attached to the ticket.</summary>
    [Get("/api/file/get-attachments-info")]
    Task<AttachmentInfoDto[]> GetAttachmentsInfoAsync(int id, CancellationToken cancellationToken);
}

/// <summary>A ticket's page for the ticket users (roadmap item P-010): the route equals the controller's.</summary>
public interface ITicketApi
{
    /// <summary>The form of an activity (roadmap item P-012); 404 for a ticket or an activity that does not exist.</summary>
    [Get("/api/ticket/{ticketId}/activity/{activity}")]
    Task<TicketActivityFormDto> GetActivityFormAsync(int ticketId, string activity, CancellationToken cancellationToken);

    /// <summary>Performs the activity; 204, 403 when the ticket's state and the user's role do not allow it, 404 for a ticket or an activity that does not exist.</summary>
    [Post("/api/ticket/{ticketId}/activity/{activity}")]
    Task PerformActivityAsync(int ticketId, string activity, [Body] TicketActivityValues values, CancellationToken cancellationToken);

    /// <summary>The new ticket form of the user (roadmap item P-011).</summary>
    [Get("/api/ticket/new")]
    Task<NewTicketFormDto> GetNewTicketFormAsync(CancellationToken cancellationToken);

    /// <summary>Creates the ticket; 400 with each field's messages for a form that is not valid.</summary>
    [Post("/api/ticket/new")]
    Task<CreatedTicketDto> CreateTicketAsync([Body] NewTicket ticket, CancellationToken cancellationToken);

    /// <summary>The ticket; 404 for a ticket that does not exist.</summary>
    [Get("/api/ticket/{ticketId}")]
    Task<TicketDto> GetTicketAsync(int ticketId, CancellationToken cancellationToken);

    /// <summary>Subscribes the user to the ticket, or ends the subscription; 404 for a ticket that does not exist.</summary>
    [Post("/api/ticket/{ticketId}/change-subscription")]
    Task<TicketSubscriptionDto> ChangeSubscriptionAsync(int ticketId, CancellationToken cancellationToken);
}

/// <summary>
/// The API's own command (roadmap item P-016): the tickets of the numbers into the search index after their save, or, with none, the
/// index rebuilt from every ticket (DEV-12, at start).
/// </summary>
public sealed record UpdateSearchIndex(int[]? TicketIds);

/// <summary>The API's own query: the signed-in user's search for <paramref name="Term"/> in the selected project (roadmap item P-016).</summary>
public sealed record SearchTickets(string UserId, string? Term);

/// <summary>
/// A ticket found (<c>Views/Search/Index.cshtml</c>): its number, title and status, its project, tags, priority, category and type, its
/// users by display name, its last update, and its details as text without markup, cut after 100 characters.
/// </summary>
public sealed record SearchResultDto(
    int TicketId,
    string Title,
    string TicketStatusName,
    string? ProjectName,
    string[] Tags,
    string? Priority,
    string? Category,
    string? TicketType,
    string? AssignedToName,
    string? OwnerName,
    string? LastUpdateByName,
    DateTimeOffset LastUpdateDate,
    string DetailsText);

/// <summary>
/// The search page: the line that names the projects searched, shown when a term was searched and more than one project exists, and
/// the tickets found, best match first.
/// </summary>
public sealed record SearchResultsDto(string? ProjectLine, SearchResultDto[] Tickets);

/// <summary>The search's API for the ticket users (roadmap item P-016): the route equals the controller's.</summary>
public interface ISearchApi
{
    /// <summary>The tickets found for the term in the user's selected project; none without a term.</summary>
    [Get("/api/search")]
    Task<SearchResultsDto> SearchAsync([Query] string? term, CancellationToken cancellationToken);
}

/// <summary>The API's own command (roadmap item P-017): the search index removed, every entry gone, until it is populated or a ticket saved.</summary>
public sealed record RemoveSearchIndex;

/// <summary>
/// The search index management's API for administrators (roadmap item P-017; the original's <c>SearchManagerController</c>), its actions
/// POSTs (DEV-7): the route equals the controller's.
/// </summary>
public interface ISearchManagerApi
{
    /// <summary>The index removed; 204.</summary>
    [Post("/api/admin/search-manager/remove-index")]
    Task RemoveIndexAsync(CancellationToken cancellationToken);

    /// <summary>The index rebuilt from every ticket; 204.</summary>
    [Post("/api/admin/search-manager/populate-index")]
    Task PopulateIndexAsync(CancellationToken cancellationToken);
}

/// <summary>
/// "Remove Demo Data" for the domain and the push notifications (roadmap item P-025; the original's <c>DemoDataManager.RemoveAllData</c>
/// and <c>DemoPushNotificationDataManager.RemoveAllPushNotificationData</c>): every ticket and its parts, every project but Default, the
/// user settings, the notification settings and queue, and both settings rows back at their defaults.
/// </summary>
public sealed record RemoveAllData;

/// <summary>
/// The demo data management's API for administrators (roadmap item P-025; the original's <c>DataManagementController</c>), its actions
/// POSTs (DEV-7): the route equals the controller's.
/// </summary>
public interface IDataManagementApi
{
    /// <summary>All data removed but the signed-in administrator and the Default project, then the start's seeds again (DEV-21); 204.</summary>
    [Post("/api/admin/data-management/remove-demo-data")]
    Task RemoveDemoDataAsync(CancellationToken cancellationToken);

    /// <summary>The demo data set up again, then the start's seeds again (DEV-21); 204.</summary>
    [Post("/api/admin/data-management/create-demo-data")]
    Task CreateDemoDataAsync(CancellationToken cancellationToken);
}

/// <summary>The project selection's API for every signed-in user (roadmap item P-009, DEV-10): the route equals the controller's.</summary>
public interface INavigationApi
{
    /// <summary>The project menu of the user.</summary>
    [Get("/api/navigation/project-menu")]
    Task<ProjectMenuDto> GetProjectMenuAsync(CancellationToken cancellationToken);

    /// <summary>Keeps the project chosen, when it exists or is 0; 204 either way, as the original redirects either way.</summary>
    [Post("/api/navigation/change-project")]
    Task ChangeProjectAsync([Body] ChangeProject command, CancellationToken cancellationToken);
}

/// <summary>The tickets' API for the ticket users (internal, help desk, administrators): the route equals the controller's.</summary>
public interface ITicketsApi
{
    /// <summary>At most 10 distinct tag names that start with the term, for the tag picker (the original's <c>/auto-complete/tag-list</c>).</summary>
    [Get("/api/auto-complete/tag-list")]
    Task<TagSuggestionDto[]> GetTagListAsync([Query] string? term, CancellationToken cancellationToken);

    /// <summary>One page of one of the user's lists, or of the first list of the user's role without a list name; 404 for a list the user has not.</summary>
    [Get("/api/tickets/list")]
    Task<TicketListDto> GetTicketListAsync([Query] string? listName, [Query] int page, CancellationToken cancellationToken);

    /// <summary>The filter bar's post, kept in the user's settings; answers the list's first page.</summary>
    [Post("/api/tickets/filter")]
    Task<TicketListDto> FilterTicketListAsync([Body] FilterTicketList command, CancellationToken cancellationToken);

    /// <summary>A header's click, kept in the user's settings; answers the list's page the command names.</summary>
    [Post("/api/tickets/sort")]
    Task<TicketListDto> SortTicketListAsync([Body] SortTicketList command, CancellationToken cancellationToken);

    /// <summary>Every list of the user back to its defaults; 204.</summary>
    [Post("/api/tickets/reset-user-lists")]
    Task ResetTicketListsAsync(CancellationToken cancellationToken);
}
