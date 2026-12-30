using System.Text.Json;

namespace Deskizr.Application.Tickets.Domain;

/// <summary>
/// TicketDesk's application settings, one row, its parts kept as JSON (<c>dbo.ApplicationSettings</c>,
/// <c>TicketDesk.Domain/Model/ApplicationSettings.cs</c> and <c>ApplicaitonSettingsModel/</c>).
/// </summary>
public sealed class ApplicationSetting
{
    /// <summary>The one application name the original stores its settings under.</summary>
    public const string TicketDesk = "TicketDesk";

    private static readonly JsonSerializerOptions s_json = new() { WriteIndented = false };

    public required string ApplicationName { get; set; }

    public string? PermissionsSettingsJson { get; set; }

    public string? SelectListSettingsJson { get; set; }

    public string? SecuritySettingsJson { get; set; }

    public string? ClientSettingsJson { get; set; }

    /// <summary>The settings a new <c>ApplicationSetting</c> of the original holds, serialized as the original serializes them.</summary>
    public static ApplicationSetting Default() => new()
    {
        ApplicationName = TicketDesk,
        PermissionsSettingsJson = JsonSerializer.Serialize(
            new PermissionsSetting(AllowInternalUsersToEditPriority: false, AllowInternalUsersToEditTags: true, AllowInternalUsersToSetAssigned: false, AllowInternalUsersToSetOwner: false),
            s_json),
        SelectListSettingsJson = JsonSerializer.Serialize(
            new SelectListSetting(["Software", "Hardware", "Network"], ["High", "Medium", "Low"], ["Problem", "Question", "Request"]), s_json),
        SecuritySettingsJson = JsonSerializer.Serialize(new SecuritySetting(["TdPendingUsers"], DefaultLogonDomain: null), s_json),
        ClientSettingsJson = JsonSerializer.Serialize(new ClientSetting([]), s_json),
    };

    /// <summary>The select lists of the forms (roadmap item P-011); the defaults while none is written.</summary>
    public SelectListSetting SelectLists() =>
        Read<SelectListSetting>(SelectListSettingsJson) ?? JsonSerializer.Deserialize<SelectListSetting>(Default().SelectListSettingsJson!)!;

    /// <summary>What the internal users may set on a ticket; the defaults while none is written.</summary>
    public PermissionsSetting Permissions() =>
        Read<PermissionsSetting>(PermissionsSettingsJson) ?? JsonSerializer.Deserialize<PermissionsSetting>(Default().PermissionsSettingsJson!)!;

    /// <summary>The editor of a ticket's text, <c>summernote</c> unless the settings name another (<c>ClientSettingExtensions.cs:7-19</c>).</summary>
    public string DefaultTextEditorType() =>
        Read<ClientSetting>(ClientSettingsJson)?.Settings?.GetValueOrDefault(EditorKey) ?? "summernote";

    /// <summary>The root of the links in the ticket e-mail, empty unless the settings name one (<c>ClientSettingExtensions.cs:12-15</c>).</summary>
    public string DefaultSiteRootUrl() =>
        Read<ClientSetting>(ClientSettingsJson)?.Settings?.GetValueOrDefault("DefaultSiteRootUrl") ?? string.Empty;

    /// <summary>
    /// The roles a registered user gets, as stored, and TdPendingUsers after them when they lack it: the original's setter adds it whenever
    /// the list is set, on its read as on its save (<c>ApplicaitonSettingsModel/ApplicationSecuritySetting.cs:41-52</c>).
    /// </summary>
    public IReadOnlyList<string> DefaultNewUserRoles() => WithPendingUsers(Read<SecuritySetting>(SecuritySettingsJson)?.DefaultNewUserRoles ?? []);

    /// <summary>
    /// The application settings page saved (roadmap item P-019; the original's <c>ApplicationSettingsController.Index</c> post): the
    /// permissions, the lists and the default roles replaced, TdPendingUsers always among the roles; the text editor set beside the other
    /// client settings, which stay; the default logon domain, no longer on the page (DEV-8), kept as stored.
    /// </summary>
    public void Change(PermissionsSetting permissions, SelectListSetting lists, IEnumerable<string> defaultNewUserRoles, string? defaultTextEditorType)
    {
        ArgumentNullException.ThrowIfNull(defaultNewUserRoles);
        PermissionsSettingsJson = JsonSerializer.Serialize(permissions, s_json);
        SelectListSettingsJson = JsonSerializer.Serialize(lists, s_json);
        SecuritySettingsJson = JsonSerializer.Serialize(
            new SecuritySetting([.. WithPendingUsers(defaultNewUserRoles)], Read<SecuritySetting>(SecuritySettingsJson)?.DefaultLogonDomain), s_json);
        var client = Read<ClientSetting>(ClientSettingsJson)?.Settings ?? [];
        client[EditorKey] = defaultTextEditorType;
        ClientSettingsJson = JsonSerializer.Serialize(new ClientSetting(client), s_json);
    }

    /// <summary>
    /// The push notification settings page's site root URL saved (roadmap item P-023, <c>PushNotificationSettingsController.cs:63</c>): its
    /// last slashes cut, an empty one stored empty, beside the other client settings, which stay.
    /// </summary>
    public void ChangeSiteRootUrl(string? siteRootUrl)
    {
        var client = Read<ClientSetting>(ClientSettingsJson)?.Settings ?? [];
        client["DefaultSiteRootUrl"] = (siteRootUrl ?? string.Empty).TrimEnd('/');
        ClientSettingsJson = JsonSerializer.Serialize(new ClientSetting(client), s_json);
    }

    private const string EditorKey = "DefaultTextEditorType";

    private const string PendingUsers = "TdPendingUsers";

    private static List<string> WithPendingUsers(IEnumerable<string> roles)
    {
        var list = roles.ToList();
        if (!list.Contains(PendingUsers))
        {
            list.Add(PendingUsers);
        }

        return list;
    }

    private static T? Read<T>(string? json)
        where T : class => string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<T>(json);

    private sealed record SecuritySetting(string[] DefaultNewUserRoles, string? DefaultLogonDomain);

    private sealed record ClientSetting(Dictionary<string, string?> Settings);
}
