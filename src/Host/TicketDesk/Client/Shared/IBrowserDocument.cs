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

    /// <summary>Tells the browser the page's language, as the root element's <c>lang</c>.</summary>
    Task SetLanguageAsync(string language);

    /// <summary>Puts the focus on the main heading, as the framework does after a navigation; nothing when the page has none.</summary>
    Task FocusMainHeadingAsync();
}
