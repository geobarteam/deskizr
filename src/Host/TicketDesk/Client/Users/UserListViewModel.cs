using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users;

public sealed class UserListViewModel(IUserAdministrationServiceDelegate users, NavigationManager navigation) : IUserListViewModel
{
    public UserListDto? List { get; private set; }

    public IReadOnlyList<PagerItem> Pager => List is { } list ? TicketListPager.Items(list.Page, list.PageCount) : [];

    public async Task LoadAsync(int page) => List = UserPages.Done(await users.GetUsersAsync(page, CancellationToken.None));

    public void Open(string id) => navigation.NavigateTo(UserPages.Edit(id));
}
