using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.ResetTicketLists;

/// <summary>Every list of the user back to its defaults (roadmap item P-008).</summary>
public interface IResetTicketListsHandler
{
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.ResetTicketLists command, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>TicketCenterController.ResetUserLists</c> (<c>TicketDesk.Web.Client/Controllers/TicketCenterController.cs:34-42</c>,
/// <c>UserSettingsManager.ResetAllListSettingsForUserAsync</c>); the selected project stays.
/// </summary>
public sealed class ResetTicketListsHandler(IUserSettingRepository settings, IUnitOfWork unitOfWork) : IResetTicketListsHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Tickets.ResetTicketLists command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var setting = await UserSettings.LoadAsync(settings, command.UserId, cancellationToken);
        setting.ResetLists(command.IsHelpDeskUser);
        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }
}
