namespace Deskizr.Host.TicketDesk.Client.Shared.Services;

/// <summary>
/// What a form's service delegate answers: the value, or the API's refusal as each message with the field it belongs to, in the order the
/// API gave them; an empty field for a message of the whole form.
/// </summary>
public sealed record FieldResult<T>(T? Value, IReadOnlyList<KeyValuePair<string, string>> Errors);
