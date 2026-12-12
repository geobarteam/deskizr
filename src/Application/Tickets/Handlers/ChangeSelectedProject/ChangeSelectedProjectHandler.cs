using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.ChangeSelectedProject;

/// <summary>The project the user chose in the project menu (roadmap item P-009).</summary>
public interface IChangeSelectedProjectHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.ChangeSelectedProject command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>NavigationController.ChangeProject</c> (<c>TicketDesk.Web.Client/Controllers/NavigationController.cs:44-59</c>):
/// the project is kept in the user's settings only when it exists or is 0, all projects; otherwise nothing changes, and neither is an
/// error, as the original redirects either way.
/// </summary>
public sealed class ChangeSelectedProjectHandler(IUserSettingRepository settings, IProjectRepository projects, IUnitOfWork unitOfWork)
    : IChangeSelectedProjectHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Tickets.ChangeSelectedProject command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.ProjectId == 0 || await projects.ExistsAsync(command.ProjectId, cancellationToken))
        {
            var setting = await UserSettings.LoadAsync(settings, command.UserId, cancellationToken);
            setting.SelectedProjectId = command.ProjectId;
            await unitOfWork.SaveAsync(cancellationToken);
        }

        return Unit.Default;
    }
}
