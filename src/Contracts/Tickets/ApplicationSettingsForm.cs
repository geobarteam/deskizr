namespace Deskizr.Contracts.Tickets;

/// <summary>
/// The application settings form (the original's <c>Views/ApplicationSettings/Index.cshtml</c> and the post of
/// <c>ApplicationSettingsController.Index</c>): the internal users' four permissions, the default text editor, the three select lists and
/// the default new user roles. The default logon domain is not on it (DEV-8).
/// </summary>
public sealed record ApplicationSettingsForm
{
    public bool AllowInternalUsersToEditPriority { get; set; }

    public bool AllowInternalUsersToEditTags { get; set; }

    public bool AllowInternalUsersToSetOwner { get; set; }

    public bool AllowInternalUsersToSetAssigned { get; set; }

    /// <summary><c>summernote</c> or <c>pagedown</c>.</summary>
    public string? DefaultTextEditorType { get; set; }

    public string[] TicketTypes { get; set; } = [];

    public string[] Categories { get; set; } = [];

    public string[] Priorities { get; set; } = [];

    /// <summary>The names of the roles a registered user gets.</summary>
    public string[] DefaultRoles { get; set; } = [];
}
