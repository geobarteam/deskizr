using Refit;

namespace Deskizr.Host.TicketDesk.Client.Shared.Services;

/// <summary>What a service delegate answers: the value, or the message to show.</summary>
public sealed record ServiceResult<T>(T? Value, string? Error);

/// <summary>
/// What a form's service delegate answers: the value, or the API's refusal as each message with the field it belongs to, in the order the
/// API gave them; an empty field for a message of the whole form.
/// </summary>
public sealed record FieldResult<T>(T? Value, IReadOnlyList<KeyValuePair<string, string>> Errors);

public static class ServiceResult
{
    public static ServiceResult<T> Ok<T>(T value) => new(value, null);

    public static ServiceResult<T> Failed<T>(string error) => new(default, error);
}

public static class ServiceCalls
{
    public const string Unreachable = "The API could not be reached.";

    private const string ProblemJson = "application/problem+json";

    /// <summary>One failure handling for every call: the API's problem details become the message; no exception reaches the view model.</summary>
    public static async Task<ServiceResult<T>> CallAsync<T>(Func<Task<T>> call)
    {
        ArgumentNullException.ThrowIfNull(call);
        try
        {
            return ServiceResult.Ok(await call());
        }
        catch (ApiException exception)
        {
            var problem = exception.ContentHeaders?.ContentType?.MediaType == ProblemJson ? await exception.GetContentAsAsync<ProblemDetails>() : null;
            return ServiceResult.Failed<T>(problem?.Title ?? $"The API answered {exception.ReasonPhrase ?? "with an error"}.");
        }
        catch (HttpRequestException)
        {
            return ServiceResult.Failed<T>(Unreachable);
        }
    }

    /// <summary>
    /// The messages of a refusal, for a form's validation summary: each field's message of the problem details, in their order, or else
    /// its title; no exception reaches the view model.
    /// </summary>
    public static async Task<IReadOnlyList<string>> RefusalAsync(Func<Task> call)
    {
        ArgumentNullException.ThrowIfNull(call);
        try
        {
            await call();
            return [];
        }
        catch (ApiException exception)
        {
            var problem = exception.ContentHeaders?.ContentType?.MediaType == ProblemJson ? await exception.GetContentAsAsync<ProblemDetails>() : null;
            return problem?.Errors is { Count: > 0 } errors
                ? [.. errors.Values.SelectMany(messages => messages)]
                : [problem?.Title ?? $"The API answered {exception.ReasonPhrase ?? "with an error"}."];
        }
        catch (HttpRequestException)
        {
            return [Unreachable];
        }
    }

    /// <summary>
    /// The messages of a refusal, each with its field, for a form that shows them at their fields: each field's messages of the problem
    /// details, in their order, or else its title as a message of the whole form; no exception reaches the view model.
    /// </summary>
    public static async Task<IReadOnlyList<KeyValuePair<string, string>>> FieldRefusalAsync(Func<Task> call)
    {
        ArgumentNullException.ThrowIfNull(call);
        try
        {
            await call();
            return [];
        }
        catch (ApiException exception)
        {
            var problem = exception.ContentHeaders?.ContentType?.MediaType == ProblemJson ? await exception.GetContentAsAsync<ProblemDetails>() : null;
            return problem?.Errors is { Count: > 0 } errors
                ? [.. errors.SelectMany(field => field.Value.Select(message => new KeyValuePair<string, string>(field.Key, message)))]
                : [new(string.Empty, problem?.Title ?? $"The API answered {exception.ReasonPhrase ?? "with an error"}.")];
        }
        catch (Exception exception) when (exception is HttpRequestException or ApiRequestException)
        {
            // Refit's generated client wraps a request that never reached the API in its ApiRequestException.
            return [new(string.Empty, Unreachable)];
        }
    }

    /// <summary>The same, for a call that answers nothing: true on success.</summary>
    public static Task<ServiceResult<bool>> CallAsync(Func<Task> call)
    {
        ArgumentNullException.ThrowIfNull(call);
        return CallAsync(async () =>
        {
            await call();
            return true;
        });
    }
}
