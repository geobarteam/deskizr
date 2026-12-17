namespace Deskizr.Host.TicketDesk.Client.Shared.Services;

/// <summary>What a service delegate answers: the value, or the message to show.</summary>
public sealed record ServiceResult<T>(T? Value, string? Error);

public static class ServiceResult
{
    public static ServiceResult<T> Ok<T>(T value) => new(value, null);

    public static ServiceResult<T> Failed<T>(string error) => new(default, error);
}
