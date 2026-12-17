namespace Deskizr.Application.Users.Domain;

/// <summary>
/// The roles a registered user gets (roadmap item P-006): the default new user roles of TicketDesk's security settings
/// (<c>dbo.ApplicationSettings.SecuritySettingsJson</c>), and always TdPendingUsers, which the original adds whenever the list is set
/// (<c>TicketDesk.Domain/Model/ApplicaitonSettingsModel/ApplicationSecuritySetting.cs:41-52</c>); without settings, the original's default.
/// </summary>
public static class NewUserRoles
{
    public const string PendingUsers = "TdPendingUsers";

    public static IReadOnlyList<string> From(string? securitySettingsJson)
    {
        var roles = new List<string>();
        if (!string.IsNullOrEmpty(securitySettingsJson))
        {
            using var settings = System.Text.Json.JsonDocument.Parse(securitySettingsJson);
            // A list that is no array fails, as the original's setter fails on a null list (ApplicationSecuritySetting.cs:46).
            if (settings.RootElement.TryGetProperty("DefaultNewUserRoles", out var list))
            {
                roles.AddRange(list.EnumerateArray().Select(role => role.GetString()!));
            }
        }

        if (!roles.Contains(PendingUsers))
        {
            roles.Add(PendingUsers);
        }

        return roles;
    }
}
