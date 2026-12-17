using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Shared;

/// <summary>What the client reads from and writes to the browser's document: its cookies and its Referer.</summary>
public interface IBrowserDocument
{
    /// <summary>The document's cookies, as <c>document.cookie</c> gives them.</summary>
    Task<string> GetCookiesAsync();

    /// <summary>Writes one cookie, as an assignment to <c>document.cookie</c> does.</summary>
    Task SetCookieAsync(string cookie);

    /// <summary>The address of the page that led to this document, as <c>document.referrer</c> gives it; empty without one.</summary>
    Task<string> GetReferrerAsync();
}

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

    private async ValueTask<IJSObjectReference> ModuleAsync() =>
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/document.js");
}
