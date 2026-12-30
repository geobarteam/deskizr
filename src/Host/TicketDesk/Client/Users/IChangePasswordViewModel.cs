using Deskizr.Contracts.Users;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>
/// The change-password page (<c>AccountController.ChangePassword</c>, <c>AccountController.cs:45-81</c>, and
/// <c>Views/Account/ChangePassword.cshtml</c>): the form, the API's refusal in the validation summary with the fields emptied, and the
/// manage page with its message after a change.
/// </summary>
public interface IChangePasswordViewModel
{
    ChangePassword Model { get; }

    /// <summary>The messages of the API's refusal, shown in the validation summary.</summary>
    IReadOnlyList<string> Errors { get; }

    /// <summary>A new visit of the page: an empty form and no message.</summary>
    void Load();

    /// <summary>A post the form's own rules refused: the API's earlier messages go.</summary>
    void Refused();

    Task SubmitAsync(CancellationToken cancellationToken);
}
