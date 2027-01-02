using System.Globalization;
using Deskizr.Contracts.Localization.DesignSystem;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace Deskizr.Host.TicketDesk.Client.Shared;

/// <summary>
/// MudBlazor's own words, such as the name of the button that clears a field, from Deskizr's texts under MudBlazor's keys (spec
/// DesignSystem, BR-12). A key without a text is said to be missing: MudBlazor then shows its English word.
/// </summary>
public sealed class DeskizrMudLocalizer : MudLocalizer
{
    public override LocalizedString this[string key] =>
        Strings.ResourceManager.GetString(key, CultureInfo.CurrentUICulture) is { } text
            ? new LocalizedString(key, text)
            : new LocalizedString(key, key, resourceNotFound: true);
}
