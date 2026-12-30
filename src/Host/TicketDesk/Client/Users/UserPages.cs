using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>The addresses of the user administration's pages, and the one failure handling of its reads.</summary>
public static class UserPages
{
    public const string List = "/admin/users";

    public const string New = "/admin/new";

    public const string PendingRole = "TdPendingUsers";

    public static string Edit(string id) => $"/admin/user/{id}";

    /// <summary>The value, or the error page when the API failed.</summary>
    public static T Done<T>(ServiceResult<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Error is { } error ? throw new InvalidOperationException(error) : result.Value!;
    }
}
