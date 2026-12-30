using Deskizr.Host.TicketDesk.Client.Shared;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Home;

public sealed class LanguageViewModel(IBrowserDocument browser, NavigationReferrer referrer, NavigationManager navigation, TimeProvider clock) : ILanguageViewModel
{
    public async Task ChooseAsync(string? name)
    {
        // The cookie first: the navigation below loads the client again, which then reads it.
        await browser.SetCookieAsync(ClientCulture.Cookie(name, clock));
        var from = referrer.Previous ?? await browser.GetReferrerAsync();
        navigation.NavigateTo(ReturnAddress(from, navigation.BaseUri), forceLoad: true, replace: true);
    }

    /// <summary>
    /// Where the language address goes: the referring page when it is a page of this application (the same scheme, host and port,
    /// under the client's base path), otherwise the home page, <paramref name="baseUri"/> (DEV-4).
    /// </summary>
    public static string ReturnAddress(string? referrer, string baseUri)
    {
        var home = new Uri(baseUri, UriKind.Absolute);
        var local = Uri.TryCreate(referrer, UriKind.Absolute, out var page)
            && Uri.Compare(page, home, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0
            && page.AbsolutePath.StartsWith(home.AbsolutePath, StringComparison.Ordinal);
        return local ? referrer! : baseUri;
    }
}
