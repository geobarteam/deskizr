using Refit;

namespace Deskizr.Contracts.Tickets;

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
