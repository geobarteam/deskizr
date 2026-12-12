using System.Linq.Expressions;
using Deskizr.Application.Shared.Domain;
using Deskizr.Application.Tickets.Domain;
using Deskizr.Application.Users.Queries.GetUserDisplayInfo;
using Deskizr.Application.Users.Queries.GetUsersInRole;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using LanguageExt;
using Microsoft.EntityFrameworkCore;
using DomainStrings = Deskizr.Contracts.Localization.Domain.Strings;

namespace Deskizr.Application.Tickets.Queries.GetTicketList;

/// <summary>One page of one of the signed-in user's ticket lists (roadmap item P-008).</summary>
public interface IGetTicketListQuery
{
    /// <summary>The list; not found for a list the user has not, invalid for a page below 1.</summary>
    Task<Either<Error, TicketListDto>> Execute(Contracts.Tickets.GetTicketList query, CancellationToken cancellationToken);
}

/// <summary>
/// The original's <c>TicketCenterListViewModel</c> (<c>TicketDesk.Web.Client/Models/TicketCenterListViewModel.cs:28-85</c>) with its
/// <c>FilterBarViewModel</c>: the user's lists, the list's filters and the selected project's filter applied to the tickets, its sort, one
/// page of its page size; each row's owner and assigned user named from the user display name cache; the owner filter offers the
/// internal users, the assigned filter the help desk users.
/// </summary>
public sealed class GetTicketListQuery(
    IReadOnlyDataStore store,
    IGetUserDisplayInfoQuery userDisplayInfo,
    IGetUsersInRoleQuery usersInRole,
    IClock clock) : IGetTicketListQuery
{
    public async Task<Either<Error, TicketListDto>> Execute(Contracts.Tickets.GetTicketList query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.Page < 1)
        {
            return Error.Invalid("The page number must be 1 or more.");
        }

        var setting = await store.Query<UserSetting>().SingleOrDefaultAsync(found => found.UserId == query.UserId, cancellationToken)
            ?? new UserSetting { UserId = query.UserId };
        var lists = setting.Lists(query.IsHelpDeskUser);
        var listName = query.ListName ?? (query.IsHelpDeskUser ? TicketListSetting.Unassigned : TicketListSetting.MyTickets);
        if (UserSetting.Named(lists, listName) is not { } list)
        {
            return Error.NotFound($"No list '{listName}'.");
        }

        var tickets = Filter(store.Query<Ticket>(), list.FilterColumns);
        var projectId = setting.SelectedProjectId ?? 0;
        if (projectId != 0 && await store.Query<Project>().AnyAsync(project => project.ProjectId == projectId, cancellationToken))
        {
            tickets = tickets.Where(ticket => ticket.ProjectId == projectId);
        }

        var total = await tickets.CountAsync(cancellationToken);
        var rows = await Sort(tickets, list.SortColumns)
            .Skip((query.Page - 1) * list.ItemsPerPage)
            .Take(list.ItemsPerPage)
            .Select(ticket => new { Ticket = ticket, ticket.Project!.ProjectName })
            .ToListAsync(cancellationToken);

        var names = (await userDisplayInfo.Execute(new GetUserDisplayInfo(), cancellationToken)).IfLeft([]).ToDictionary(user => user.Id, user => user.DisplayName);
        var owners = (await usersInRole.Execute(new GetUsersInRole(TicketDeskRoles.InternalUsers), cancellationToken)).IfLeft([]);
        var assignedUsers = (await usersInRole.Execute(new GetUsersInRole(TicketDeskRoles.HelpDeskUsers), cancellationToken)).IfLeft([]);
        var today = clock.Now.ToLocalTime().Date;

        return new TicketListDto(
            list.ListName,
            [.. lists.OrderBy(entry => entry.ListMenuDisplayOrder).Select(entry => new TicketListMenuEntryDto(entry.ListName, DisplayName(entry.ListName)))],
            [.. list.SortColumns.Select(sort => new TicketListSortColumnDto(sort.ColumnName, sort.SortDirection == ColumnSortDirection.Descending))],
            new TicketListFilterDto(
                list.ItemsPerPage,
                list.SelectedTicketStatus,
                list.SelectedOwner,
                list.SelectedAssignedTo,
                list.DisabledFilterColumnNames.Contains(TicketListSetting.TicketStatusColumn),
                list.DisabledFilterColumnNames.Contains(TicketListSetting.OwnerColumn),
                list.DisabledFilterColumnNames.Contains(TicketListSetting.AssignedToColumn)),
            [.. rows.Select(row => Row(row.Ticket, row.ProjectName, names, today))],
            query.Page,
            total > 0 ? (int)Math.Ceiling(total / (double)list.ItemsPerPage) : 0,
            total,
            await store.Query<Project>().CountAsync(cancellationToken) > 1,
            owners,
            assignedUsers);
    }

    /// <summary>The name a list shows: a default list's from the resources (<c>UserTicketListSetting.ListDisplayName</c>), any other its own.</summary>
    private static string DisplayName(string listName) => listName switch
    {
        TicketListSetting.Unassigned => DomainStrings.DefaultListNameUnassigned,
        TicketListSetting.AssignedToMe => DomainStrings.DefaultListNameAssignedToMe,
        TicketListSetting.MyTickets => DomainStrings.DefaultListNameMyTickets,
        TicketListSetting.OpenTickets => DomainStrings.DefaultListNameOpenTickets,
        TicketListSetting.HistoryTickets => DomainStrings.DefaultListNameHistoryTickets,
        _ => listName,
    };

    /// <summary>
    /// A row (<c>Views/TicketCenter/_TicketList.cshtml:74-125</c>): an unknown or no user has no name (<c>TicketExtensions.GetUserInfo</c>);
    /// an open ticket (neither resolved nor closed) is due on its due date and overdue after it (<c>Ticket.cs:125-150</c>).
    /// </summary>
    private static TicketListItemDto Row(Ticket ticket, string? projectName, Dictionary<string, string> names, DateTime today)
    {
        var open = ticket.TicketStatus is not TicketStatus.Resolved and not TicketStatus.Closed;
        var due = ticket.DueDate?.DateTime.Date;
        return new TicketListItemDto(
            ticket.TicketId,
            ticket.Title,
            projectName,
            ticket.TicketStatus.ToString(),
            names.GetValueOrDefault(ticket.Owner),
            ticket.AssignedTo is null ? null : names.GetValueOrDefault(ticket.AssignedTo),
            ticket.TicketType,
            ticket.Category,
            ticket.Priority,
            ticket.TargetDate,
            ticket.DueDate,
            ticket.CreatedDate,
            ticket.LastUpdateDate,
            open && due == today,
            open && due < today);
    }

    /// <summary>
    /// The list's filters (<c>UserSettingExtensions.ApplyToQuery</c>, <c>UserSettingExtensions.cs:55-92</c>): each column equals its value,
    /// or differs from it when the filter says so; a filter without a value matches the tickets without one.
    /// </summary>
    private static IQueryable<Ticket> Filter(IQueryable<Ticket> tickets, IEnumerable<TicketListFilterColumn> filters)
    {
        foreach (var filter in filters)
        {
            var equal = filter.UseEqualityComparison != false;
            var value = filter.ColumnValue;
            tickets = filter.ColumnName switch
            {
                TicketListSetting.TicketStatusColumn when Enum.Parse<TicketStatus>(value!) is var status =>
                    equal ? tickets.Where(ticket => ticket.TicketStatus == status) : tickets.Where(ticket => ticket.TicketStatus != status),
                TicketListSetting.OwnerColumn =>
                    equal ? tickets.Where(ticket => ticket.Owner == value) : tickets.Where(ticket => ticket.Owner != value),
                TicketListSetting.AssignedToColumn =>
                    equal ? tickets.Where(ticket => ticket.AssignedTo == value) : tickets.Where(ticket => ticket.AssignedTo != value),
                _ => throw new InvalidOperationException($"A list filters on an unknown column, {filter.ColumnName}."),
            };
        }

        return tickets;
    }

    /// <summary>The list's sort, its columns in order (<c>UserSettingExtensions.ApplyToQuery</c>, <c>UserSettingExtensions.cs:29-47</c>).</summary>
    private static IQueryable<Ticket> Sort(IQueryable<Ticket> tickets, IEnumerable<TicketListSortColumn> sorts)
    {
        IOrderedQueryable<Ticket>? ordered = null;
        foreach (var sort in sorts)
        {
            ordered = sort.ColumnName switch
            {
                "TicketId" => By(tickets, ordered, ticket => ticket.TicketId, sort),
                "Title" => By(tickets, ordered, ticket => ticket.Title, sort),
                "TicketStatus" => By(tickets, ordered, ticket => ticket.TicketStatus, sort),
                "Owner" => By(tickets, ordered, ticket => ticket.Owner, sort),
                "AssignedTo" => By(tickets, ordered, ticket => ticket.AssignedTo, sort),
                "TicketType" => By(tickets, ordered, ticket => ticket.TicketType, sort),
                "Category" => By(tickets, ordered, ticket => ticket.Category, sort),
                "Priority" => By(tickets, ordered, ticket => ticket.Priority, sort),
                "TargetDate" => By(tickets, ordered, ticket => ticket.TargetDate, sort),
                "DueDate" => By(tickets, ordered, ticket => ticket.DueDate, sort),
                "CreatedDate" => By(tickets, ordered, ticket => ticket.CreatedDate, sort),
                "LastUpdateDate" => By(tickets, ordered, ticket => ticket.LastUpdateDate, sort),
                _ => throw new InvalidOperationException($"A list sorts on an unknown column, {sort.ColumnName}."),
            };
        }

        return ordered ?? tickets;
    }

    private static IOrderedQueryable<Ticket> By<TKey>(
        IQueryable<Ticket> tickets, IOrderedQueryable<Ticket>? ordered, Expression<Func<Ticket, TKey>> key, TicketListSortColumn sort)
    {
        var descending = sort.SortDirection == ColumnSortDirection.Descending;
        return ordered is null
            ? descending ? tickets.OrderByDescending(key) : tickets.OrderBy(key)
            : descending ? ordered.ThenByDescending(key) : ordered.ThenBy(key);
    }
}
