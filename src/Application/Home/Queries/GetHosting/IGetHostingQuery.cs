using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Home;
using LanguageExt;

namespace Deskizr.Application.Home.Queries.GetHosting;

/// <summary>Where the API runs, for the home page's Azure greeting.</summary>
public interface IGetHostingQuery
{
    Task<Either<Error, HostingDto>> Execute(CancellationToken cancellationToken);
}
