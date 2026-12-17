using Deskizr.Contracts.Users;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Users;

public sealed class EditProfileViewModel(
    IAccountServiceDelegate account,
    ICurrentUserService currentUser,
    NavigationManager navigation) : IEditProfileViewModel
{
    /// <summary>The signed-in user's user name, read with the profile and posted with the form (DEV-29).</summary>
    private string? _userName;

    public ProfileForm Model { get; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var profile = await account.GetProfileAsync(cancellationToken);
        _userName = profile.Value?.UserName;
        Model.Email = profile.Value?.Email;
        Model.DisplayName = profile.Value?.DisplayName;
        Errors = profile.Error is { } error ? [error] : [];
    }

    public void Refused() => Errors = [];

    public async Task SubmitAsync(CancellationToken cancellationToken)
    {
        var result = await account.EditProfileAsync(new EditProfile { UserName = _userName, Email = Model.Email, DisplayName = Model.DisplayName }, cancellationToken);
        Errors = result.Errors;
        if (result.Value)
        {
            await currentUser.RefreshAsync(cancellationToken);
            navigation.NavigateTo($"/account/manage?Message={AccountMessageId.ProfileSaveSuccess}");
        }
    }
}
