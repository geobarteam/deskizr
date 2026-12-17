namespace Deskizr.Host.TicketDesk.Client.Home;

/// <summary>
/// The language address <c>/language?name=</c> (the original's <c>HomeController.SetLanguage</c>,
/// <c>TicketDesk.Web.Client/Controllers/HomeController.cs:25-38</c>): it writes the <c>_culture</c> cookie and loads the page it
/// came from again, now in that language, or the home page without one; a page of another site is not gone back to (DEV-4).
/// </summary>
public interface ILanguageViewModel
{
    Task ChooseAsync(string? name);
}
