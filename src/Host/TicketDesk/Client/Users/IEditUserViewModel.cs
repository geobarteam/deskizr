using Deskizr.Contracts.Users;

namespace Deskizr.Host.TicketDesk.Client.Users;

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
