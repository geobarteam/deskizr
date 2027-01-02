using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Shared;

/// <summary>
/// The browser's document through the client's script module <c>wwwroot/js/document.js</c>, imported once and kept for the
/// client's life, as the document is.
/// </summary>
public sealed class BrowserDocument(IJSRuntime js) : IBrowserDocument
{
    private IJSObjectReference? _module;

    public async Task<string> GetCookiesAsync() => await (await ModuleAsync()).InvokeAsync<string>("getCookies");

    public async Task SetCookieAsync(string cookie) => await (await ModuleAsync()).InvokeVoidAsync("setCookie", cookie);

    public async Task<string> GetReferrerAsync() => await (await ModuleAsync()).InvokeAsync<string>("getReferrer");

    public async Task SetLanguageAsync(string language) => await (await ModuleAsync()).InvokeVoidAsync("setLanguage", language);

    public async Task FocusMainHeadingAsync() => await (await ModuleAsync()).InvokeVoidAsync("focusMainHeading");

    private async ValueTask<IJSObjectReference> ModuleAsync() =>
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/document.js");
}
