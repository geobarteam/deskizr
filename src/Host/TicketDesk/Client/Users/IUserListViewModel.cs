using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Tickets;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>
/// The user list (the original's <c>UserAdministrationController.Index</c> and <c>PageList</c>, <c>Views/UserAdministration/Index.cshtml</c>
/// and <c>_UserList.cshtml</c>): one page of users, a row that opens the user's page on a click, and the pager, which shows another page in
/// place, as the original's Ajax pager does. A list the API cannot give shows the error page.
/// </summary>
public interface IUserListViewModel
{
    UserListDto? List { get; }

    IReadOnlyList<PagerItem> Pager { get; }

    Task LoadAsync(int page);

    void Open(string id);
}
