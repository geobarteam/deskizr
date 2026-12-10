using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Shared;

/// <summary>
/// The page before the current one inside the client: what a browser sends as the Referer when a link leads to another page of a
/// server-rendered site, such as the original. A navigation inside the client loads no document, so <c>document.referrer</c> does
/// not change; this follows the client's own navigations instead. Registered once, and created before the router, at the start.
/// </summary>
public sealed class NavigationReferrer : IDisposable
{
    private readonly NavigationManager navigation;
    private string current;

    public NavigationReferrer(NavigationManager navigation)
    {
        this.navigation = navigation;
        current = navigation.Uri;
        navigation.LocationChanged += OnLocationChanged;
    }

    /// <summary>The address of the page before the current one; null on the first page of a visit.</summary>
    public string? Previous { get; private set; }

    public void Dispose() => navigation.LocationChanged -= OnLocationChanged;

    private void OnLocationChanged(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs e)
    {
        Previous = current;
        current = e.Location;
    }
}
