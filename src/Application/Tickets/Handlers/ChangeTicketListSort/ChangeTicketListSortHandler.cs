using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using LanguageExt;

namespace Deskizr.Application.Tickets.Handlers.ChangeTicketListSort;

/// <summary>A header's click: a list's sort kept in the user's settings (roadmap item P-008).</summary>
public interface IChangeTicketListSortHandler
{
    /// <summary>Done; not found for a list the user has not, invalid for a column no header names.</summary>
    Task<Either<Error, Unit>> Handle(Contracts.Tickets.ChangeTicketListSort command, CancellationToken cancellationToken);
}

/// <summary>The original's <c>TicketCenterController.SortList</c> (<c>TicketDesk.Web.Client/Controllers/TicketCenterController.cs:84-127</c>).</summary>
public sealed class ChangeTicketListSortHandler(IUserSettingRepository settings, IUnitOfWork unitOfWork) : IChangeTicketListSortHandler
{
    public async Task<Either<Error, Unit>> Handle(Contracts.Tickets.ChangeTicketListSort command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var sort = command.Sort;
        if (!TicketListSetting.SortableColumns.Contains(sort.ColumnName))
        {
            return Error.Invalid($"No column '{sort.ColumnName}' to sort by.");
        }

        var setting = await UserSettings.LoadAsync(settings, command.UserId, cancellationToken);
        var lists = setting.Lists(command.IsHelpDeskUser);
        if (UserSetting.Named(lists, sort.ListName) is not { } list)
        {
            return Error.NotFound($"No list '{sort.ListName}'.");
        }

        list.ChangeSort(sort.ColumnName, sort.IsMultiSort);
        setting.Keep(lists);
        await unitOfWork.SaveAsync(cancellationToken);
        return Unit.Default;
    }
}
