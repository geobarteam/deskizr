using System.Text.Json;
using System.Text.Json.Nodes;

namespace Deskizr.Application.Tickets.Domain;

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
