namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>What a form's post came to: done (with its value), or the messages of its refusal.</summary>
public sealed record FormResult<T>(T? Value, IReadOnlyList<string> Errors);
