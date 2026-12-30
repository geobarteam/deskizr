using Deskizr.Contracts.Tickets;

namespace Deskizr.Contracts.Users;

/// <summary>
/// A user's edit page: the account, none for a user who does not exist (the original goes to the list); the end of a lock, in UTC, for
/// its "unlock at" hint; and every role the roles list offers, by name and display name.
/// </summary>
public sealed record UserEditDto(UserAccountForm? Account, DateTime? LockoutEndUtc, RoleOptionDto[] Roles);
