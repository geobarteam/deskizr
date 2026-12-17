using System.Globalization;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>The addresses of the user administration's pages, and the one failure handling of its reads.</summary>
public static class UserPages
{
    public const string List = "/admin/users";

    public const string New = "/admin/new";

    public const string PendingRole = "TdPendingUsers";

    public static string Edit(string id) => $"/admin/user/{id}";

    /// <summary>The value, or the error page when the API failed.</summary>
    public static T Done<T>(ServiceResult<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Error is { } error ? throw new InvalidOperationException(error) : result.Value!;
    }
}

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

public sealed class UserListViewModel(IUserAdministrationServiceDelegate users, NavigationManager navigation) : IUserListViewModel
{
    public UserListDto? List { get; private set; }

    public IReadOnlyList<PagerItem> Pager => List is { } list ? TicketListPager.Items(list.Page, list.PageCount) : [];

    public async Task LoadAsync(int page) => List = UserPages.Done(await users.GetUsersAsync(page, CancellationToken.None));

    public void Open(string id) => navigation.NavigateTo(UserPages.Edit(id));
}

/// <summary>
/// The new user page (the original's <c>UserAdministrationController.New</c> and <c>Views/UserAdministration/New.cshtml</c>): the form, the
/// API's refusal in the validation summary with the password fields emptied and the rest kept, the list after the user was created.
/// </summary>
public interface INewUserViewModel
{
    Register Model { get; }

    IReadOnlyList<string> Errors { get; }

    /// <summary>A post the form's own rules refused: the API's earlier messages go.</summary>
    void Refused();

    Task SubmitAsync();
}

public sealed class NewUserViewModel(IUserAdministrationServiceDelegate users, NavigationManager navigation) : INewUserViewModel
{
    public Register Model { get; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public void Refused() => Errors = [];

    public async Task SubmitAsync()
    {
        Errors = await users.CreateAsync(Model with { }, CancellationToken.None);
        if (Errors.Count > 0)
        {
            // The original's password fields never show a value again.
            Model.Password = null;
            Model.ConfirmPassword = null;
            return;
        }

        navigation.NavigateTo(UserPages.List);
    }
}

/// <summary>
/// The roles list on a user's page in the browser (DEV-27): the original's <c>Scripts/ticketdesk/admin-edit-user.js</c> kept through
/// JavaScript interop (<c>wwwroot/js/admin-edit-user.js</c>): select2 on the roles, Pending Approval taken out when another is chosen.
/// </summary>
public interface IUserRolesEditor
{
    Task StartAsync(IReadOnlyList<RoleOptionDto> roles, IReadOnlyList<string> selected, string pendingRole);

    Task<string[]> ReadAsync();

    Task StopAsync();
}

public sealed class UserRolesEditor(IJSRuntime js) : IUserRolesEditor, IAsyncDisposable, IDisposable
{
    private IJSObjectReference? _module;

    /// <summary>A container disposed synchronously holds no module to release: the browser's runtime keeps none past the page.</summary>
    public void Dispose() => _module = null;

    public async Task StartAsync(IReadOnlyList<RoleOptionDto> roles, IReadOnlyList<string> selected, string pendingRole)
    {
        _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/admin-edit-user.js");
        await _module.InvokeVoidAsync("start", roles, selected, pendingRole, CultureInfo.CurrentUICulture.Name);
    }

    public async Task<string[]> ReadAsync() =>
        await (_module ?? throw new InvalidOperationException("The roles list is not started.")).InvokeAsync<string[]>("read");

    public async Task StopAsync()
    {
        if (_module is not null)
        {
            await _module.InvokeVoidAsync("stop");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            await _module.DisposeAsync();
            _module = null;
        }
    }
}

/// <summary>
/// A user's page (the original's <c>UserAdministrationController.Edit</c> and <c>Delete</c>, <c>Views/UserAdministration/Edit.cshtml</c>):
/// the list for a user who does not exist; the account, its lock's end while the account shows locked, and the roles list started on it
/// once the page shows it; a save sends the account with the roles chosen and goes to the list, or shows the API's refusal and keeps what
/// was typed, as the original's helpers show the posted values; the delete dialog deletes and goes to the list, or shows the page again,
/// read anew, for one's own account. A read or a delete the API cannot do shows the error page.
/// </summary>
public interface IEditUserViewModel
{
    UserAccountForm Model { get; }

    /// <summary>The end of the lock, in UTC, while the stored account shows locked; none otherwise.</summary>
    DateTime? UnlockAt { get; }

    IReadOnlyList<string> Errors { get; }

    bool ShowRoleDescriptions { get; }

    bool DeleteDialogOpen { get; }

    Task LoadAsync(string id);

    /// <summary>Starts the roles list after a render that shows a newly read account; nothing otherwise.</summary>
    Task ShowRolesAsync();

    void Refused();

    Task SubmitAsync();

    void ToggleRoleDescriptions();

    void OpenDeleteDialog();

    void CloseDeleteDialog();

    Task DeleteAsync();

    Task StopAsync();
}

public sealed class EditUserViewModel(IUserAdministrationServiceDelegate users, IUserRolesEditor editor, NavigationManager navigation) : IEditUserViewModel
{
    private string? _id;

    private UserEditDto? _page;

    private bool _rolesPending;

    public UserAccountForm Model { get; private set; } = new();

    public DateTime? UnlockAt { get; private set; }

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public bool ShowRoleDescriptions { get; private set; }

    public bool DeleteDialogOpen { get; private set; }

    public async Task LoadAsync(string id)
    {
        this._id = id;
        var edit = UserPages.Done(await users.GetUserAsync(id, CancellationToken.None));
        if (edit.Account is not { } account)
        {
            navigation.NavigateTo(UserPages.List);
            return;
        }

        _page = edit;
        Model = account with { };
        UnlockAt = account.IsLocked ? edit.LockoutEndUtc : null;
        Errors = [];
        DeleteDialogOpen = false;
        _rolesPending = true;
    }

    public async Task ShowRolesAsync()
    {
        if (!_rolesPending || _page is null)
        {
            return;
        }

        _rolesPending = false;
        await editor.StartAsync(_page.Roles, Model.Roles, UserPages.PendingRole);
    }

    public void Refused() => Errors = [];

    public async Task SubmitAsync()
    {
        var account = Model with { Roles = await editor.ReadAsync() };
        Errors = await users.UpdateAsync(_id!, account, CancellationToken.None);
        if (Errors.Count == 0)
        {
            navigation.NavigateTo(UserPages.List);
        }
    }

    public void ToggleRoleDescriptions() => ShowRoleDescriptions = !ShowRoleDescriptions;

    public void OpenDeleteDialog() => DeleteDialogOpen = true;

    public void CloseDeleteDialog() => DeleteDialogOpen = false;

    public async Task DeleteAsync()
    {
        var deleted = UserPages.Done(await users.DeleteAsync(_id!, CancellationToken.None));
        if (deleted.BackToList)
        {
            navigation.NavigateTo(UserPages.List);
            return;
        }

        await LoadAsync(_id!);
    }

    public Task StopAsync() => editor.StopAsync();
}
