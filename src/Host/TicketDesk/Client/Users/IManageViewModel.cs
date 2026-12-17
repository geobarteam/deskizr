namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>The manage page (<c>AccountController.Manage</c>, <c>AccountController.cs:34-43</c>, and <c>Views/Account/Manage.cshtml</c>).</summary>
public interface IManageViewModel
{
    /// <summary>
    /// The status message of the outcome <paramref name="message"/> names, by the enum's name whatever its case or by its number, as
    /// ASP.NET MVC binds it; null for no outcome or one it does not know.
    /// </summary>
    string? StatusMessage(string? message);
}
