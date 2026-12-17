using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

/// <summary>The addresses of the project administration's pages, and the one failure handling of its reads.</summary>
public static class ProjectPages
{
    public const string List = "/admin/projects";

    public static string Edit(int projectId) => $"/admin/project/{projectId}";

    /// <summary>The value, or the error page when the API failed.</summary>
    public static T Done<T>(ServiceResult<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.Error is { } error ? throw new InvalidOperationException(error) : result.Value!;
    }
}
