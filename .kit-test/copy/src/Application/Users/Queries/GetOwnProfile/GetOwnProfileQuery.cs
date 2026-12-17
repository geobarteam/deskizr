using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;
using Microsoft.EntityFrameworkCore;

namespace Deskizr.Application.Users.Queries.GetOwnProfile;

/// <summary>The signed-in user's profile, as the edit-profile page shows it (roadmap item P-005).</summary>
public interface IGetOwnProfileQuery
{
    Task<Either<Error, ProfileDto>> Execute(Contracts.Users.GetOwnProfile query, CancellationToken cancellationToken);
}

/// <summary>The original's <c>AccountController.EditProfile</c> GET (<c>TicketDesk.Web.Client/Controllers/AccountController.cs:84-89</c>).</summary>
public sealed class GetOwnProfileQuery(IReadOnlyDataStore store) : IGetOwnProfileQuery
{
    public async Task<Either<Error, ProfileDto>> Execute(Contracts.Users.GetOwnProfile query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var profile = await store.Query<TicketDeskUser>()
            .Where(user => user.Id == query.UserId)
            .Select(user => new ProfileDto(user.UserName, user.Email, user.DisplayName))
            .SingleOrDefaultAsync(cancellationToken);
        return profile is null ? Error.NotFound("No signed-in user.") : profile;
    }
}
