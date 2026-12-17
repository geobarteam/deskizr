namespace Deskizr.Contracts.Users;

/// <summary>
/// The API's own command: a visitor registers (<c>UserController.cs:68-112</c>); refused while registration is off (DEV-9).
/// </summary>
public sealed record RegisterUser(string UserName, string Email, string Password, string DisplayName, bool RegisterEnabled);
