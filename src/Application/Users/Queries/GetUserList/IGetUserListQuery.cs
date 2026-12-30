using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Queries.GetUserList;

/// <summary>One page of the user list (roadmap item P-020).</summary>
public interface IGetUserListQuery
{
    Task<Either<Error, UserListDto>> Execute(Contracts.Users.GetUserList query, CancellationToken cancellationToken);
}
