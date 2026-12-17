using Deskizr.Application.Shared.Domain;
using Deskizr.Contracts.Tickets;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.UpdateApplicationSettings;

/// <summary>The application settings saved (roadmap item P-019).</summary>
public interface IUpdateApplicationSettingsHandler
{
    /// <summary>The page again, as the original shows it after its post.</summary>
    Task<Either<Error, ApplicationSettingsDto>> Handle(Contracts.Tickets.UpdateApplicationSettings command, CancellationToken cancellationToken);
}
