using Deskizr.Contracts.Users;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>
/// The edit-profile page (<c>AccountController.EditProfile</c>, <c>AccountController.cs:83-126</c>, and
/// <c>Views/Account/EditProfile.cshtml</c>): the user's e-mail address and display name, posted with the signed-in user's user name,
/// which the original's form leaves out so that it can never save (DEV-29); the API's refusal in the validation summary with the values
/// kept, and the manage page with its message after a save.
/// </summary>
public interface IEditProfileViewModel
{
    ProfileForm Model { get; }

    /// <summary>The messages of the API's refusal, shown in the validation summary.</summary>
    IReadOnlyList<string> Errors { get; }

    Task LoadAsync(CancellationToken cancellationToken);

    /// <summary>A post the form's own rules refused: the API's earlier messages go.</summary>
    void Refused();

    Task SubmitAsync(CancellationToken cancellationToken);
}
