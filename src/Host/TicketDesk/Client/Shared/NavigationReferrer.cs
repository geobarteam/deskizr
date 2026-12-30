using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace Deskizr.Host.TicketDesk.Client.Shared;

/// <summary>
/// The page before the current one inside the client: what a browser sends as the Referer when a link leads to another page of a
/// server-rendered site, such as the original. A navigation inside the client loads no document, so <c>document.referrer</c> does
/// not change; this follows the client's own navigations instead. Registered once, as the navigation is, and created before the
/// router, at the start (Program.Main).
/// </summary>
public sealed class NavigationReferrer
{
    private string _current;

    public NavigationReferrer(NavigationManager navigation)
    {
        _current = navigation.Uri;
        navigation.LocationChanged += OnLocationChanged;
    }

    /// <summary>The address of the page before the current one; null on the first page of a visit.</summary>
    public string? Previous { get; private set; }

    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        Previous = _current;
        _current = e.Location;
    }
}
