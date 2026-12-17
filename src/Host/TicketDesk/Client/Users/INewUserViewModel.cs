using Deskizr.Contracts.Users;

namespace Deskizr.Host.TicketDesk.Client.Users;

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
