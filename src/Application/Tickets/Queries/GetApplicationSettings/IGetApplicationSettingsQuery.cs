using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Queries.GetApplicationSettings;

/// <summary>The application settings page (roadmap item P-019).</summary>
public interface IGetApplicationSettingsQuery
{
    Task<Either<Error, ApplicationSettingsDto>> Execute(Contracts.Tickets.GetApplicationSettings query, CancellationToken cancellationToken);
}
