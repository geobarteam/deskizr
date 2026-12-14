using Refit;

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

/// <summary>A role the default new user roles may name: its name and its display name.</summary>
public sealed record RoleOptionDto(string Name, string? DisplayName);

/// <summary>The application settings page: the stored settings and every role.</summary>
public sealed record ApplicationSettingsDto(ApplicationSettingsForm Settings, RoleOptionDto[] Roles);

/// <summary>The API's own query (roadmap item P-019): the application settings page.</summary>
public sealed record GetApplicationSettings;

/// <summary>The API's own command (roadmap item P-019): the application settings saved.</summary>
public sealed record UpdateApplicationSettings(ApplicationSettingsForm Settings);

/// <summary>
/// The application settings' API for administrators (roadmap item P-019; the original's <c>ApplicationSettingsController</c>), its form
/// posted as JSON (DEV-7): the route equals the controller's.
/// </summary>
public interface IApplicationSettingsApi
{
    [Get("/api/admin/application-settings")]
    Task<ApplicationSettingsDto> GetAsync(CancellationToken cancellationToken);

    /// <summary>The settings saved; the page again, as the original shows it after its post.</summary>
    [Post("/api/admin/application-settings")]
    Task<ApplicationSettingsDto> UpdateAsync([Body] ApplicationSettingsForm settings, CancellationToken cancellationToken);
}
