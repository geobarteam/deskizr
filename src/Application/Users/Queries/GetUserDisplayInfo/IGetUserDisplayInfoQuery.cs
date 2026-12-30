using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Queries.GetUserDisplayInfo;

/// <summary>Every user's display name, for the pages that name other users (roadmap item P-008).</summary>
public interface IGetUserDisplayInfoQuery
{
    Task<Either<Error, UserDisplayInfoDto[]>> Execute(Contracts.Users.GetUserDisplayInfo query, CancellationToken cancellationToken);
}
