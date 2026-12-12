using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.ChangeTicketListFilter;

/// <summary>The filter bar's post: a list's page size and filters kept in the user's settings (roadmap item P-008).</summary>
public interface IChangeTicketListFilterHandler
{
    /// <summary>Done; not found for a list the user has not, invalid for a page size below 1.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.ChangeTicketListFilter command, CancellationToken cancellationToken);
}

/// <summary>The original's <c>TicketCenterController.FilterList</c> (<c>TicketDesk.Web.Client/Controllers/TicketCenterController.cs:63-82</c>).</summary>
public sealed class ChangeTicketListFilterHandler(IUserSettingRepository settings, IUnitOfWork unitOfWork) : IChangeTicketListFilterHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Tickets.ChangeTicketListFilter command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var form = command.Filter;
        if (form.PageSize < 1)
        {
            return Error.Invalid("The page size must be 1 or more.");
        }

        var setting = await UserSettings.LoadAsync(settings, command.UserId, cancellationToken);
        var lists = setting.Lists(command.IsHelpDeskUser);
        if (UserSetting.Named(lists, form.ListName) is not { } list)
        {
            return Error.NotFound($"No list '{form.ListName}'.");
        }

        list.ModifyFilterSettings(form.PageSize, form.TicketStatus, form.Owner, form.AssignedTo);
        setting.Keep(lists);
        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }
}
