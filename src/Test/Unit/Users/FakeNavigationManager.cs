using Microsoft.AspNetCore.Components;

namespace Deskizr.Test.Unit.Users;

/// <summary>A navigation manager that records where it was sent.</summary>
public sealed class FakeNavigationManager : NavigationManager
{
    public FakeNavigationManager() => Initialize("https://localhost/", "https://localhost/");

    public List<(string Uri, bool Replace)> Navigated { get; } = [];

    protected override void NavigateToCore(string uri, NavigationOptions options) => Navigated.Add((uri, options.ReplaceHistoryEntry));
}
