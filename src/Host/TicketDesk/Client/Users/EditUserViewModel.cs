using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users;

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
        var outcome = await users.DeleteAsync(_id!, CancellationToken.None);
        if (outcome.Deleted is not { } deleted)
        {
            // Refused, as a refused save is (DEV-46): the messages on the page, the dialog closed.
            DeleteDialogOpen = false;
            Errors = outcome.Refusal;
            return;
        }

        if (deleted.BackToList)
        {
            navigation.NavigateTo(UserPages.List);
            return;
        }

        await LoadAsync(_id!);
    }

    public Task StopAsync() => editor.StopAsync();
}
