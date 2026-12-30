namespace Deskizr.Contracts.Users;

/// <summary>
/// The new ticket broadcast's destinations made to follow the settings at the API's start (roadmap item P-021): the custom address, or
/// every help desk user and administrator.
/// </summary>
public sealed record EnsureBroadcastDestinations(bool IsBroadcastEnabled, bool ToCustomAddress, string? Address, string? DisplayName);
