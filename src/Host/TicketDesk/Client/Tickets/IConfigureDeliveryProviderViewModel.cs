using Deskizr.Contracts.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>
/// A delivery provider's configuration page (the original's <c>ConfigureDeliveryProvider</c> and <c>ConfigureDeliveryProvider.cshtml</c>),
/// opened with the type name the original stores: its fields as stored, a password never (DEV-19). A save goes back to the settings, or
/// shows each of the API's messages at its field. A type name the original does not have, or a configuration the API cannot give, shows
/// the error page.
/// </summary>
public interface IConfigureDeliveryProviderViewModel
{
    DeliveryProviderConfigurationDto? Page { get; }

    bool IsEnabled { get; set; }

    /// <summary>Each field's value by its name, a checkbox <c>true</c> or <c>false</c>.</summary>
    Dictionary<string, string?> Values { get; }

    /// <summary>The API's message of each field it refused.</summary>
    IReadOnlyDictionary<string, string> Errors { get; }

    Task LoadAsync(string? providerAssemblyQualifiedName);

    Task SubmitAsync();
}
