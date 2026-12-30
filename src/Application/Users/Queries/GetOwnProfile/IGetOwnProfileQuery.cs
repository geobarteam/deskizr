using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Queries.GetOwnProfile;

/// <summary>The signed-in user's profile, as the edit-profile page shows it (roadmap item P-005).</summary>
public interface IGetOwnProfileQuery
{
    Task<Either<Error, ProfileDto>> Execute(Contracts.Users.GetOwnProfile query, CancellationToken cancellationToken);
}
