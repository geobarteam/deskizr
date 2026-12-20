using Deskizr.Contracts.Users;

namespace Deskizr.Host.TicketDesk.Client.Users;

/// <summary>What a delete of a user answers: the API's answer, or the messages of its refusal (such as a demo account in demo mode, DEV-46).</summary>
public sealed record UserDeleteOutcome(UserDeletedDto? Deleted, IReadOnlyList<string> Refusal);
