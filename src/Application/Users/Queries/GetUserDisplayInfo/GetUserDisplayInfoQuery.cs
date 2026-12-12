using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Users.Domain;
using Deskizr.Contracts.Users;
using LanguageExt;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Deskizr.Application.Users.Queries.GetUserDisplayInfo;

/// <summary>Every user's display name, for the pages that name other users (roadmap item P-008).</summary>
public interface IGetUserDisplayInfoQuery
{
    Task<Either<Error, UserDisplayInfoDto[]>> Execute(Contracts.Users.GetUserDisplayInfo query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>UserDisplayInfoCache</c> (<c>TicketDesk.Web.Identity/Model/UserDisplayInfoCache.cs:40-60</c>): every user read once
/// and kept in the memory cache for 15 minutes from then, under the original's key. The original never clears it on a change of a user,
/// so a new display name shows once the 15 minutes have passed.
/// </summary>
public sealed class GetUserDisplayInfoQuery(IReadOnlyDataStore store, IMemoryCache cache) : IGetUserDisplayInfoQuery
{
    public const string CacheKey = "user-info-cache";

    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    public async Task<Either<Error, UserDisplayInfoDto[]>> Execute(Contracts.Users.GetUserDisplayInfo query, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(CacheKey, out UserDisplayInfoDto[]? users))
        {
            return users!;
        }

        users = await store.Query<TicketDeskUser>()
            .Select(user => new UserDisplayInfoDto(user.Id, user.Email, user.DisplayName))
            .ToArrayAsync(cancellationToken);

        // The 15 minutes from now on the cache's own clock, as the original's absolute expiration counts them from its read.
        cache.Set(CacheKey, users, Lifetime);
        return users;
    }
}
