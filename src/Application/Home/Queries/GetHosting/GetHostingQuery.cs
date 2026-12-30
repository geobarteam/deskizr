using Deskizr.Application.Home.Domain;
using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Home;
using LanguageExt;

namespace Deskizr.Application.Home.Queries.GetHosting;

public sealed class GetHostingQuery(IHostingPlatform platform) : IGetHostingQuery
{
    public Task<Either<Error, HostingDto>> Execute(CancellationToken cancellationToken) =>
        Task.FromResult<Either<Error, HostingDto>>(new HostingDto(platform.OnAzureAppService));
}
