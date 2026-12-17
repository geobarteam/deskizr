using System.Text.Json;
using System.Text.Json.Nodes;

namespace Deskizr.Application.Tickets.Domain;

/// <summary>A sort column's direction (<c>TicketDesk.Domain/Model/UserSettingsModel/UserTicketListModel/ColumnSortDirection.cs</c>).</summary>
public enum ColumnSortDirection
{
    Ascending = 0,
    Descending = 1,
}

/// <summary>A column of a list's sort (<c>UserTicketListSortColumn.cs</c>).</summary>
public sealed record TicketListSortColumn(string ColumnName, ColumnSortDirection SortDirection);

/// <summary>
/// A filter of a list (<c>UserTicketListFilterColumn.cs</c>): the column equals the value, or differs from it when
/// <see cref="UseEqualityComparison"/> is false; a null value matches no value (an unassigned ticket).
/// </summary>
public sealed class TicketListFilterColumn(string columnName)
{
    public string ColumnName { get; } = columnName;

    public bool? UseEqualityComparison { get; set; }

    public string? ColumnValue { get; set; }
}

/// <summary>
/// One of a user's ticket lists, with its sort, its filters and its page size (the original's <c>UserTicketListSetting</c>,
/// <c>TicketDesk.Domain/Model/UserSettingsModel/UserTicketListModel/UserTicketListSetting.cs</c>).
/// </summary>
public sealed class TicketListSetting
{
    public const string Unassigned = "unassigned";
    public const string AssignedToMe = "assignedToMe";
    public const string MyTickets = "mytickets";
    public const string OpenTickets = "opentickets";
    public const string HistoryTickets = "historytickets";

    public const string TicketStatusColumn = "TicketStatus";
    public const string OwnerColumn = "Owner";
    public const string AssignedToColumn = "AssignedTo";

    /// <summary>The filter values of the original's select lists (<c>UserTicketListFilterColumnExtensions.cs</c>).</summary>
    public const string Any = "Any";
    public const string Open = "Open";
    public const string Anyone = "anyone";
    public const string NoOne = "unassigned";

    private const string Closed = nameof(TicketStatus.Closed);

    /// <summary>The columns of the list's headers, each of which sorts it (<c>Views/TicketCenter/_TicketList.cshtml:33-69</c>).</summary>
    public static IReadOnlyList<string> SortableColumns { get; } =
        ["TicketId", "Title", TicketStatusColumn, OwnerColumn, AssignedToColumn, "TicketType", "Category", "Priority", "TargetDate", "DueDate", "CreatedDate", "LastUpdateDate"];

    public required string ListName { get; init; }

    public int ListMenuDisplayOrder { get; init; }

    public int ItemsPerPage { get; set; }

    public List<TicketListSortColumn> SortColumns { get; init; } = [];

    public List<TicketListFilterColumn> FilterColumns { get; init; } = [];

    public List<string> DisabledFilterColumnNames { get; init; } = [];

    /// <summary>
    /// The original's <c>ModifyFilterSettings</c> (<c>UserTicketListSetting.cs:142-158</c>): the page size, and each filter the list does
    /// not disable; an empty value leaves its filter as it is.
    /// </summary>
    public void ModifyFilterSettings(int pageSize, string? ticketStatus, string? owner, string? assignedTo)
    {
        ItemsPerPage = pageSize;
        if (!DisabledFilterColumnNames.Contains(TicketStatusColumn))
        {
            ChangeTicketStatusFilter(ticketStatus);
        }

        if (!DisabledFilterColumnNames.Contains(OwnerColumn))
        {
            ChangeUserFilter(OwnerColumn, owner, allowsNoOne: false);
        }

        if (!DisabledFilterColumnNames.Contains(AssignedToColumn))
        {
            ChangeUserFilter(AssignedToColumn, assignedTo, allowsNoOne: true);
        }
    }

    /// <summary>
    /// A click on a column's header (<c>TicketCenterController.SortList</c>, <c>TicketCenterController.cs:95-122</c>): a multi-sort adds
    /// the column ascending or takes it out, never the last one; otherwise a column in the sort flips its direction, and any other becomes
    /// the only sort, ascending.
    /// </summary>
    public void ChangeSort(string columnName, bool isMultiSort)
    {
        var index = SortColumns.FindIndex(column => column.ColumnName == columnName);
        if (isMultiSort)
        {
            if (index < 0)
            {
                SortColumns.Add(new TicketListSortColumn(columnName, ColumnSortDirection.Ascending));
            }
            else if (SortColumns.Count > 1)
            {
                SortColumns.RemoveAt(index);
            }
        }
        else if (index >= 0)
        {
            var column = SortColumns[index];
            SortColumns[index] = column with
            {
                SortDirection = column.SortDirection == ColumnSortDirection.Ascending ? ColumnSortDirection.Descending : ColumnSortDirection.Ascending,
            };
        }
        else
        {
            SortColumns.Clear();
            SortColumns.Add(new TicketListSortColumn(columnName, ColumnSortDirection.Ascending));
        }
    }

    /// <summary>The status the filter bar shows selected (<c>FilterBarViewModel.TicketStatusSelectList</c>, <c>FilterBarViewModel.cs:61-95</c>).</summary>
    public string SelectedTicketStatus
    {
        get
        {
            var filter = Filter(TicketStatusColumn);
            if (filter is null)
            {
                return Any;
            }

            if (!string.Equals(filter.ColumnValue, Closed, StringComparison.OrdinalIgnoreCase))
            {
                return filter.ColumnValue ?? string.Empty;
            }

            return filter.UseEqualityComparison == true ? Closed : Open;
        }
    }

    /// <summary>The owner the filter bar shows selected (<c>FilterBarViewModel.cs:115-131</c>).</summary>
    public string SelectedOwner => Filter(OwnerColumn) is { } filter ? filter.ColumnValue ?? string.Empty : Anyone;

    /// <summary>The assigned user the filter bar shows selected: a filter without a value is the unassigned one (<c>FilterBarViewModel.cs:135-154</c>).</summary>
    public string SelectedAssignedTo => Filter(AssignedToColumn) is { } filter ? filter.ColumnValue ?? NoOne : Anyone;

    private TicketListFilterColumn? Filter(string columnName) => FilterColumns.SingleOrDefault(filter => filter.ColumnName == columnName);

    /// <summary>The original's <c>ChangeTicketStatusFilter</c> (<c>UserTicketListFilterColumnExtensions.cs:105-137</c>).</summary>
    private void ChangeTicketStatusFilter(string? status)
    {
        if (string.IsNullOrEmpty(status))
        {
            return;
        }

        var filter = Filter(TicketStatusColumn);
        if (status == Any)
        {
            if (filter is not null)
            {
                FilterColumns.Remove(filter);
            }

            return;
        }

        if (filter is null)
        {
            filter = new TicketListFilterColumn(TicketStatusColumn);
            FilterColumns.Add(filter);
        }

        filter.UseEqualityComparison = status != Open;
        filter.ColumnValue = status == Open ? Closed : status;
    }

    /// <summary>The original's <c>ChangeOwnerFilter</c> and <c>ChangeAssignedFilter</c> (<c>UserTicketListFilterColumnExtensions.cs:27-97</c>).</summary>
    private void ChangeUserFilter(string columnName, string? value, bool allowsNoOne)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        var filter = Filter(columnName);
        if (value == Anyone)
        {
            if (filter is not null)
            {
                FilterColumns.Remove(filter);
            }

            return;
        }

        if (filter is null)
        {
            filter = new TicketListFilterColumn(columnName);
            FilterColumns.Add(filter);
        }

        var noOne = allowsNoOne && value == NoOne;
        filter.UseEqualityComparison = noOne ? null : true;
        filter.ColumnValue = noOne ? null : value;
    }

    /// <summary>
    /// The lists a user starts with (<c>UserTicketListSetting.GetDefaultListSettings</c>, <c>UserTicketListSetting.cs:162-224</c>): for the
    /// help desk users and the administrators the unassigned tickets and their own assigned ones first; for everyone their own tickets,
    /// the open tickets and the history; each 20 a page, with its sort and its filters.
    /// </summary>
    public static List<TicketListSetting> Defaults(string userId, bool isHelpDeskUser)
    {
        var settings = new List<TicketListSetting>();
        var order = 0;
        if (isHelpDeskUser)
        {
            settings.Add(New(Unassigned, order++, AssignedToColumn,
                [Asc("TargetDate"), Asc("DueDate"), Desc("LastUpdateDate")], [NotClosed(), new TicketListFilterColumn(AssignedToColumn)]));
            settings.Add(New(AssignedToMe, order++, AssignedToColumn,
                [Asc(TicketStatusColumn), Asc("TargetDate"), Asc("DueDate"), Desc("LastUpdateDate")], [NotClosed(), EqualTo(AssignedToColumn, userId)]));
        }

        settings.Add(New(MyTickets, order++, OwnerColumn,
            [Asc("TargetDate"), Asc("DueDate"), Desc("LastUpdateDate")], [NotClosed(), EqualTo(OwnerColumn, userId)]));
        settings.Add(New(OpenTickets, order++, TicketStatusColumn,
            [Asc(TicketStatusColumn), Asc("TargetDate"), Asc("DueDate"), Desc("LastUpdateDate")], [NotClosed()]));
        settings.Add(New(HistoryTickets, order, TicketStatusColumn,
            [Asc(TicketStatusColumn), Desc("LastUpdateDate")], [EqualTo(TicketStatusColumn, Closed)]));
        return settings;
    }

    /// <summary>
    /// True when <paramref name="settings"/> hold every list the role needs (<c>UserTicketListSettingsCollectionExtensions.cs:8-22</c>);
    /// otherwise the original replaces them all with the defaults.
    /// </summary>
    public static bool HasRequiredLists(IReadOnlyCollection<TicketListSetting> settings, bool isHelpDeskUser)
    {
        ArgumentNullException.ThrowIfNull(settings);
        string[] required = isHelpDeskUser ? [Unassigned, AssignedToMe, MyTickets, OpenTickets, HistoryTickets] : [MyTickets, OpenTickets, HistoryTickets];
        return required.All(name => settings.Any(setting => setting.ListName == name));
    }

    private static TicketListSetting New(string name, int order, string disabled, List<TicketListSortColumn> sorts, List<TicketListFilterColumn> filters) =>
        new() { ListName = name, ListMenuDisplayOrder = order, ItemsPerPage = 20, SortColumns = sorts, FilterColumns = filters, DisabledFilterColumnNames = [disabled] };

    private static TicketListSortColumn Asc(string column) => new(column, ColumnSortDirection.Ascending);

    private static TicketListSortColumn Desc(string column) => new(column, ColumnSortDirection.Descending);

    private static TicketListFilterColumn NotClosed() => new(TicketStatusColumn) { UseEqualityComparison = false, ColumnValue = Closed };

    private static TicketListFilterColumn EqualTo(string column, string value) => new(column) { UseEqualityComparison = true, ColumnValue = value };
}

/// <summary>
/// A user's settings (<c>dbo.UserSettings</c>, <c>TicketDesk.Domain/Model/UserSetting.cs</c>): the ticket lists, kept as JSON under the
/// original's property names (<c>UserTicketListSettingsCollection.Serialized</c>), and the selected project.
/// </summary>
public sealed class UserSetting
{
    public required string UserId { get; init; }

    public string? ListSettingsJson { get; set; }

    public int? SelectedProjectId { get; set; }

    /// <summary>
    /// The user's lists (<c>UserSettingsManager.GetSettingsForUserAsync</c>, <c>UserSettingsManager.cs:38-68</c>): the stored ones when
    /// they hold every list the role needs, the defaults otherwise.
    /// </summary>
    public List<TicketListSetting> Lists(bool isHelpDeskUser)
    {
        var stored = Read(ListSettingsJson);
        return TicketListSetting.HasRequiredLists(stored, isHelpDeskUser) ? stored : TicketListSetting.Defaults(UserId, isHelpDeskUser);
    }

    /// <summary>The list of this name, whatever its case (<c>UserSetting.GetUserListSettingByName</c>), or null when the user has none.</summary>
    public static TicketListSetting? Named(IEnumerable<TicketListSetting> lists, string listName) =>
        lists.FirstOrDefault(list => string.Equals(list.ListName, listName, StringComparison.OrdinalIgnoreCase));

    public void Keep(IEnumerable<TicketListSetting> lists) => ListSettingsJson = Write(lists);

    /// <summary>Every list back to its defaults (<c>UserSettingsManager.ResetAllListSettingsForUserAsync</c>).</summary>
    public void ResetLists(bool isHelpDeskUser) => Keep(TicketListSetting.Defaults(UserId, isHelpDeskUser));

    private static string Write(IEnumerable<TicketListSetting> lists) =>
        new JsonArray([.. lists.Select(list => new JsonObject
        {
            ["ListName"] = list.ListName,
            ["ListMenuDisplayOrder"] = list.ListMenuDisplayOrder,
            ["ItemsPerPage"] = list.ItemsPerPage,
            ["SortColumns"] = new JsonArray([.. list.SortColumns.Select(sort => new JsonObject
            {
                ["SortDirection"] = (int)sort.SortDirection,
                ["ColumnName"] = sort.ColumnName,
            })]),
            ["FilterColumns"] = new JsonArray([.. list.FilterColumns.Select(filter => new JsonObject
            {
                ["UseEqualityComparison"] = filter.UseEqualityComparison,
                ["ColumnName"] = filter.ColumnName,
                ["ColumnValue"] = filter.ColumnValue,
            })]),
            ["DisabledFilterColumnNames"] = new JsonArray([.. list.DisabledFilterColumnNames.Select(name => (JsonNode)name)]),
        })]).ToJsonString();

    /// <summary>
    /// The stored lists; none when nothing is stored or it cannot be read. A status filter's value the original stored as the enum's
    /// number is read as its name.
    /// </summary>
    private static List<TicketListSetting> Read(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            return [.. document.RootElement.EnumerateArray().Select(list => new TicketListSetting
            {
                ListName = list.GetProperty("ListName").GetString()!,
                ListMenuDisplayOrder = list.GetProperty("ListMenuDisplayOrder").GetInt32(),
                ItemsPerPage = list.GetProperty("ItemsPerPage").GetInt32(),
                SortColumns = [.. list.GetProperty("SortColumns").EnumerateArray().Select(sort => new TicketListSortColumn(
                    sort.GetProperty("ColumnName").GetString()!, (ColumnSortDirection)sort.GetProperty("SortDirection").GetInt32()))],
                FilterColumns = [.. list.GetProperty("FilterColumns").EnumerateArray().Select(filter => new TicketListFilterColumn(filter.GetProperty("ColumnName").GetString()!)
                {
                    UseEqualityComparison = filter.GetProperty("UseEqualityComparison").ValueKind switch
                    {
                        JsonValueKind.True => true,
                        JsonValueKind.False => false,
                        _ => null,
                    },
                    ColumnValue = Value(filter.GetProperty("ColumnValue")),
                })],
                DisabledFilterColumnNames = [.. list.GetProperty("DisabledFilterColumnNames").EnumerateArray().Select(name => name.GetString()!)],
            })];
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return [];
        }
    }

    private static string? Value(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Number => ((TicketStatus)value.GetInt32()).ToString(),
        JsonValueKind.String => value.GetString(),
        _ => null,
    };
}

/// <summary>The users' settings on the data store.</summary>
public interface IUserSettingRepository
{
    Task<UserSetting?> FindAsync(string userId, CancellationToken cancellationToken);

    void Add(UserSetting setting);
}

/// <summary>The projects on the data store, for a change that names one.</summary>
public interface IProjectRepository
{
    Task<bool> ExistsAsync(int projectId, CancellationToken cancellationToken);

    /// <summary>The project to change (roadmap item P-018), or null when it does not exist.</summary>
    Task<Project?> FindAsync(int projectId, CancellationToken cancellationToken);

    /// <summary>How many projects exist.</summary>
    Task<int> CountAsync(CancellationToken cancellationToken);

    /// <summary>The tickets of the project, to move to another.</summary>
    Task<IReadOnlyList<Ticket>> TicketsOfAsync(int projectId, CancellationToken cancellationToken);

    void Add(Project project);

    void Remove(Project project);
}

/// <summary>A user's settings to change.</summary>
public static class UserSettings
{
    /// <summary>The user's settings, or new ones added for a user who has none yet (<c>UserSettingsManager.cs:44-53</c>).</summary>
    public static async Task<UserSetting> LoadAsync(IUserSettingRepository repository, string userId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(repository);
        var setting = await repository.FindAsync(userId, cancellationToken);
        if (setting is null)
        {
            setting = new UserSetting { UserId = userId };
            repository.Add(setting);
        }

        return setting;
    }
}
