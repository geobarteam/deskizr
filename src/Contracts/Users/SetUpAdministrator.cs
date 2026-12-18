namespace Deskizr.Contracts.Users;

/// <summary>
/// The first-run setup's administrator (roadmap item P-024, <c>FirstRunSetupController.cs:187-237</c>): a new user named by the e-mail
/// address, in TdAdministrators, with their e-mail notification settings; or, when the user name exists (a demo user), that user's password
/// reset, their display name set and the administrator role added.
/// </summary>
public sealed record SetUpAdministrator(string Email, string Password, string DisplayName);
