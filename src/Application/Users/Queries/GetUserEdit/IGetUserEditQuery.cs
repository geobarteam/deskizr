using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;

namespace Deskizr.Application.Users.Queries.GetUserEdit;

/// <summary>A user's edit page (roadmap item P-020).</summary>
public interface IGetUserEditQuery
{
    Task<Either<Error, UserEditDto>> Execute(Contracts.Users.GetUserEdit query, CancellationToken cancellationToken);
}
